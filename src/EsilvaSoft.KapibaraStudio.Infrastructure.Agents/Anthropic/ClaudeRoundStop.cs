namespace EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Anthropic;

internal enum ClaudeRoundStop
{
    None,
    EndTurn,
    ToolUse,
    MaxTokens,
    Refusal,
    ContextWindow,
    Other,
}
