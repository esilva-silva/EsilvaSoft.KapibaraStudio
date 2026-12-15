namespace EsilvaSoft.KapibaraStudio.Core.Agents;

/// <summary>History list row. Fields other than <see cref="Id"/> may be null for unreadable documents.</summary>
public sealed record AgentConversationSummary(
    Guid Id,
    string? ProviderId,
    string? Title,
    DateTimeOffset? UpdatedAt,
    long Revision,
    AgentConversationSummaryState State = AgentConversationSummaryState.Readable);
