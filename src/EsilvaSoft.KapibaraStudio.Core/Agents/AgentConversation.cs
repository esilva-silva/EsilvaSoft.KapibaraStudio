namespace EsilvaSoft.KapibaraStudio.Core.Agents;

/// <summary>
/// A workspace-global conversation (not bound to a tab). Persisted with optimistic concurrency: a save succeeds only
/// when the stored <see cref="Revision"/> equals the expected one, and the stored copy gets the next revision.
/// <see cref="ProviderSessionId"/> is the provider's own session (e.g. Claude Code <c>--resume</c>); it is an opaque
/// identifier, never a credential. <see cref="FormatVersion"/> lets readers refuse a newer format instead of
/// overwriting it.
/// </summary>
public sealed record AgentConversation(
    Guid Id,
    string ProviderId,
    string Title,
    string? ModelId,
    AgentOperationMode Mode,
    string? ProviderSessionId,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    long Revision,
    IReadOnlyList<AgentConversationEntry> Entries)
{
    public const int CurrentFormatVersion = 3;

    public int FormatVersion { get; init; } = CurrentFormatVersion;

    /// <summary>A durable local turn checkpoint. Readers display an interruption; the prompt is never replayed.</summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool HasPendingLocalTurn { get; init; }

    /// <summary>Omits the title and entries (user content).</summary>
    public override string ToString() =>
        $"{nameof(AgentConversation)} {{ Id = {Id}, ProviderId = {ProviderId}, Revision = {Revision}, Entries = {Entries?.Count ?? 0} }}";
}
