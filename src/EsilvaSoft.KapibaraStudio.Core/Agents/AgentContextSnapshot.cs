namespace EsilvaSoft.KapibaraStudio.Core.Agents;

/// <summary>
/// Immutable, consent-filtered context for one turn. It contains no credentials, connection strings or results;
/// fields excluded by consent are null.
/// </summary>
public sealed record AgentContextSnapshot(
    string TabId,
    long DocumentVersion,
    DateTimeOffset CapturedAtUtc,
    string? ConnectionId = null,
    string? DatabaseName = null,
    string? CollectionName = null,
    string? AuthorizedContext = null)
{
    public AgentTurnRequest ToTurnRequest(AgentTurnId turnId, string userMessage) =>
        new(turnId, userMessage, TabId, DocumentVersion, AuthorizedContext);
}
