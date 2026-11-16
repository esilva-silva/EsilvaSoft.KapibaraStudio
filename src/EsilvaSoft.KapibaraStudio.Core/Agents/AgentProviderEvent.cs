namespace EsilvaSoft.KapibaraStudio.Core.Agents;

/// <summary>Safe local detail for the stable InvalidToolCallFormat error code.</summary>
[System.Text.Json.Serialization.JsonConverter(typeof(System.Text.Json.Serialization.JsonStringEnumConverter<LocalToolCallRejection>))]
public enum LocalToolCallRejection
{
    InvalidEnvelope,
    OutsideTurnPlan,
    CallLimit,
}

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
    public int? ReasoningTokens { get; init; }
    public long? ReasoningDurationMs { get; init; }
    public bool? ReasoningTruncatedByBudget { get; init; }
    public AgentTurnOutcome? ReasoningOutcome { get; init; }
}
