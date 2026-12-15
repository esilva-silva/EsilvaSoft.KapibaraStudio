using Anthropic.Models.Messages;

namespace EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Anthropic;

internal sealed record ClaudeRoundResult(
    ClaudeRoundStop Stop,
    List<ContentBlockParam> AssistantContent,
    int AssistantChars,
    IReadOnlyList<ClaudeToolCallState> ToolCalls,
    long Tokens,
    string? Error);
