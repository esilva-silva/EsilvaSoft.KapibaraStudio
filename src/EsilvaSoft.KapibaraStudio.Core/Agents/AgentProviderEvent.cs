namespace EsilvaSoft.KapibaraStudio.Core.Agents;

/// <summary>
/// Adapter output. Native provider identifiers and exceptions stay inside the adapter. Every field is untrusted
/// model/provider data: it never authorizes a tool, grants an approval or closes a turn by itself.
/// <c>MessageId</c> is an adapter-scoped key used only to deduplicate message events inside one turn;
/// <c>ToolName</c> and <c>ArgumentsJson</c> are validated by the shared registry, never interpreted by the runtime.
/// </summary>
public sealed record AgentProviderEvent(
    AgentEventKind Kind,
    string? Text = null,
    AgentToolCallId? ToolCallId = null,
    AgentApprovalId? ApprovalId = null,
    AgentMessageId? MessageId = null,
    string? ToolName = null,
    string? ArgumentsJson = null)
{
    public AgentUsageMetrics? Usage { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public LocalToolCallRejection? ToolCallRejection { get; init; }
    /// <summary>
    /// Byte budget the provider asks of a tool's answer (<c>ToolBudget</c> of the v2 catalog). Untrusted like every
    /// field: the runtime only passes it on when it lies within the accepted range, and a handler never answers above
    /// its own limits because of it.
    /// </summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public int? ToolResultBudgetBytes { get; init; }
    public int? ReasoningTokens { get; init; }
    public long? ReasoningDurationMs { get; init; }
    public bool? ReasoningTruncatedByBudget { get; init; }
    public AgentTurnOutcome? ReasoningOutcome { get; init; }
}
