namespace EsilvaSoft.KapibaraStudio.Infrastructure.Agents.OpenAi;

internal sealed record OpenAiRoundOutcome(
    string Text, IReadOnlyList<OpenAiProposedCall> Calls, int ReceivedChars, long? Tokens, string? Failure);
