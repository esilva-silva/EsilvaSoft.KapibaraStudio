using System.Diagnostics;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;

internal static class AgentBenchCommand
{
    internal const string ReportSchema = "kapilab-agent-bench-report-v1";
    internal const int MemorySampleIntervalMs = 25;
    internal sealed record Options(int Warmup, int Iterations);
    internal readonly record struct Repetition(int Number, bool Measured);

    // Keep user/model content out of the report's types, including task IDs, generated tool names and raw errors.
    internal sealed record Sample(int Iteration, string TaskSha256, string AnswerSha256, int? Seed, bool Passed,
        string Outcome, string? Provider, string? Backend, double DurationMs, double? FirstAnswerMs,
        long? ReasoningTokens, bool ReasoningBudgetExceeded, LocalToolCallRejection? ToolCallRejection,
        long? GeneratedTokens, long? CacheReusedTokens, double? TokensPerSecond);

    internal sealed record Summary(int Turns, int Passed, int AnsweredTurns, double? FirstAnswerMsMean, double? FirstAnswerMsP95,
        long? ReasoningTokens, int ReasoningBudgetExceededTurns, int InvalidEnvelopeTurns, int OutsidePlanTurns,
        int ToolCallLimitTurns, double? TokensPerSecondMean, long PeakWorkingSetBytes);

    internal sealed record Report(string Schema, int Warmup, int Iterations, string RequestedDevice, string CacheCondition,
        string ModelDefinitionSha256, string FixtureSha256, int ContextTokens, string Thinking, int? ThinkBudgetTokens,
        IReadOnlyList<int> Seeds, int MemoryIntervalMs, Summary Summary, IReadOnlyList<Sample> Samples,
        string IdeCommit, string GenAiVersion);

    internal static bool TryOptions(bool allowed, bool inCi, int warmup, int iterations, out Options? options, out string error)
    {
        options = null;
        if (inCi) { error = "agent bench é exclusivo para execução local, fora do CI."; return false; }
        if (!allowed) { error = "agent bench exige --allow-benchmark."; return false; }
        if (warmup is < 0 or > 10) { error = "--warmup deve estar entre 0 e 10."; return false; }
        if (iterations is < 1 or > 20) { error = "--iterations deve estar entre 1 e 20."; return false; }
        options = new(warmup, iterations);
        error = "";
        return true;
    }

    internal static bool IsContinuousIntegration() =>
        IsSet("CI") || IsSet("GITHUB_ACTIONS");

    private static bool IsSet(string name) => Environment.GetEnvironmentVariable(name) is { } value &&
        (value == "1" || value.Equals("true", StringComparison.OrdinalIgnoreCase));

    internal static IEnumerable<Repetition> Repetitions(Options? options)
    {
        int warmup = options?.Warmup ?? 0, iterations = options?.Iterations ?? 1;
        for (var index = 1 - warmup; index <= iterations; index++)
            yield return new(index, index > 0);
    }

    internal static TurnMetrics? StartTurn(Options? options, Repetition repetition) =>
        options is not null && repetition.Measured ? new TurnMetrics() : null;

    internal sealed class TurnMetrics
    {
        private double? _firstAnswerMs;
        private long? _reasoningTokens;
        private bool _reasoningBudgetExceeded;
        private LocalToolCallRejection? _toolCallRejection;
        private long? _generatedTokens;
        private long? _cacheReusedTokens;

        public void Observe(AgentEvent item, double elapsedMs)
        {
            switch (item.Kind)
            {
                case AgentEventKind.MessageDelta when item.Text is { Length: > 0 }:
                    _firstAnswerMs ??= Math.Round(elapsedMs, 1);
                    break;
                case AgentEventKind.ReasoningCompleted:
                    _reasoningTokens = Add(_reasoningTokens, item.ReasoningTokens);
                    _reasoningBudgetExceeded |= item.ReasoningTruncatedByBudget == true;
                    break;
                case AgentEventKind.UsageUpdated when item.Usage is { Source: LocalAgentProvider.GenerationUsageSource } usage:
                    _generatedTokens = Add(_generatedTokens, usage.OutputTokens);
                    _cacheReusedTokens = Add(_cacheReusedTokens, usage.CacheReadTokens);
                    break;
                case AgentEventKind.AgentError:
                    _toolCallRejection = item.ToolCallRejection ??
                        (item.ErrorCode == "ToolCallLimitExceeded" ? LocalToolCallRejection.CallLimit : null);
                    break;
            }
        }

        public Sample Finish(int iteration, string taskSha256, string answer, int? seed, bool passed,
            string outcome, string? provider, string? backend, double durationMs) =>
            new(iteration, taskSha256, KapiSimFixture.Hash(answer), seed, passed, outcome, provider, backend, Math.Round(durationMs, 1),
                _firstAnswerMs, _reasoningTokens, _reasoningBudgetExceeded, _toolCallRejection,
                _generatedTokens, _cacheReusedTokens,
                durationMs > 0 && _generatedTokens is { } tokens ? Math.Round(tokens * 1000d / durationMs, 2) : null);

        private static long? Add(long? total, long? value) => value is { } count ? (total ?? 0) + count : total;
    }

    internal static Summary Summarize(IReadOnlyList<Sample> samples, long peakWorkingSetBytes)
    {
        var times = samples.Select(sample => sample.FirstAnswerMs).OfType<double>().Order().ToArray();
        var rates = samples.Select(sample => sample.TokensPerSecond).OfType<double>().ToArray();
        var reasoning = samples.Select(sample => sample.ReasoningTokens).OfType<long>().ToArray();
        return new(samples.Count, samples.Count(sample => sample.Passed), times.Length,
            times.Length == 0 ? null : Math.Round(times.Average(), 1),
            times.Length == 0 ? null : times[(int)Math.Ceiling(times.Length * 0.95) - 1],
            reasoning.Length == 0 ? null : reasoning.Sum(),
            samples.Count(sample => sample.ReasoningBudgetExceeded),
            samples.Count(sample => sample.ToolCallRejection == LocalToolCallRejection.InvalidEnvelope),
            samples.Count(sample => sample.ToolCallRejection == LocalToolCallRejection.OutsideTurnPlan),
            samples.Count(sample => sample.ToolCallRejection == LocalToolCallRejection.CallLimit),
            rates.Length == 0 ? null : Math.Round(rates.Average(), 2), peakWorkingSetBytes);
    }

    /// <summary>Samples resident memory only during measured repetitions; warm-up alone cannot set the peak.</summary>
    internal sealed class WorkingSetSampler : IAsyncDisposable
    {
        private readonly Process _process = Process.GetCurrentProcess();
        private readonly CancellationTokenSource _stop = new();
        private Task? _poll;
        private long _peak;
        private bool _stopped;

        public void Start()
        {
            if (_poll is not null || _stopped) return;
            SampleMemory();
            _poll = PollAsync();
        }

        private async Task PollAsync()
        {
            using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(MemorySampleIntervalMs));
            try
            {
                while (await timer.WaitForNextTickAsync(_stop.Token).ConfigureAwait(false)) SampleMemory();
            }
            catch (OperationCanceledException) when (_stop.IsCancellationRequested) { }
        }

        private void SampleMemory()
        {
            _process.Refresh();
            _peak = Math.Max(_peak, _process.WorkingSet64);
        }

        public async Task<long> StopAsync()
        {
            if (_stopped) return _peak;
            _stopped = true;
            await _stop.CancelAsync().ConfigureAwait(false);
            if (_poll is not null)
            {
                await _poll.ConfigureAwait(false);
                SampleMemory();
            }
            return _peak;
        }

        public async ValueTask DisposeAsync()
        {
            try { await StopAsync().ConfigureAwait(false); }
            finally { _process.Dispose(); _stop.Dispose(); }
        }
    }
}
