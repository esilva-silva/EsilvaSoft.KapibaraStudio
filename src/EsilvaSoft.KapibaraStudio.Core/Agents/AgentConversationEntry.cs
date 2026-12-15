namespace EsilvaSoft.KapibaraStudio.Core.Agents;

/// <summary>
/// One persisted entry. Message text is stored after secret redaction by the writer. Attachments are descriptors
/// only (no content); tool entries keep only <see cref="ToolName"/> and <see cref="ToolOutcome"/>.
/// </summary>
public sealed record AgentConversationEntry(
    AgentConversationEntryKind Kind,
    string Text,
    DateTimeOffset Timestamp)
{
    public IReadOnlyList<AgentAttachmentDescriptor> Attachments { get; init; } = [];

    public string? ToolName { get; init; }

    public AgentToolResultStatus? ToolOutcome { get; init; }

    public Guid? ProposalId { get; init; }

    /// <summary>Expiry for opt-in reasoning only. Other entry kinds must leave this unset.</summary>
    public DateTimeOffset? ExpiresAtUtc { get; init; }

    /// <summary>Omits the text and attachments (user content) so logs never carry them.</summary>
    public override string ToString() =>
        $"{nameof(AgentConversationEntry)} {{ Kind = {Kind}, Timestamp = {Timestamp:O}, TextLength = {Text?.Length ?? 0}, ToolName = {ToolName} }}";
}
