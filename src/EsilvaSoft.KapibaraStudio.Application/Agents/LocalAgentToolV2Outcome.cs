using System.Text.Json.Nodes;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;

/// <summary>What a composed v2 call answers: data (with <c>cut</c> and its own <c>next</c>) or an error with candidates.</summary>
internal sealed record LocalAgentToolV2Outcome(
    JsonObject? Data, bool Cut = false, JsonObject? Next = null, string? ErrorCode = null, string? Hint = null,
    IReadOnlyList<string>? Candidates = null)
{
    public bool Cancelled => ErrorCode == LocalAgentToolsV2.CancelledCode;
}
