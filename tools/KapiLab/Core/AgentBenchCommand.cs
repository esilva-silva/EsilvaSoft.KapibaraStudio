using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;

internal static class AgentBenchCommand
{
    internal const string ReportSchema = "kapilab-agent-bench-report-v1";
    internal const int MemorySampleIntervalMs = 25;


    internal static bool TryOptions(bool allowed, bool inCi, int warmup, int iterations, out AgentBenchOptions? options, out string error)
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

    internal static IEnumerable<Repetition> Repetitions(AgentBenchOptions? options)
    {
        int warmup = options?.Warmup ?? 0, iterations = options?.Iterations ?? 1;
        for (var index = 1 - warmup; index <= iterations; index++)
            yield return new(index, index > 0);
    }

    internal static AgentBenchTurnMetrics? StartTurn(AgentBenchOptions? options, Repetition repetition) =>
        options is not null && repetition.Measured ? new AgentBenchTurnMetrics() : null;

    internal static AgentBenchSummary Summarize(IReadOnlyList<AgentBenchSample> samples, long peakWorkingSetBytes)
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

}
