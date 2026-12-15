using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;

internal sealed class AgentBenchTurnMetrics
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

    public AgentBenchSample Finish(int iteration, string taskSha256, string answer, int? seed, bool passed,
        string outcome, string? provider, string? backend, double durationMs) =>
        new(iteration, taskSha256, KapiSimFixture.Hash(answer), seed, passed, outcome, provider, backend, Math.Round(durationMs, 1),
            _firstAnswerMs, _reasoningTokens, _reasoningBudgetExceeded, _toolCallRejection,
            _generatedTokens, _cacheReusedTokens,
            durationMs > 0 && _generatedTokens is { } tokens ? Math.Round(tokens * 1000d / durationMs, 2) : null);

    private static long? Add(long? total, long? value) => value is { } count ? (total ?? 0) + count : total;
}
