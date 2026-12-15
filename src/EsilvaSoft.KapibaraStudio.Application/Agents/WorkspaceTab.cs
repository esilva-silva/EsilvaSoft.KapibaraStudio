using System.Text.Json.Serialization;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;

internal sealed record WorkspaceTab(
    [property: JsonPropertyName("connectionId")] string? ConnectionId,
    [property: JsonPropertyName("connectionName")] string? ConnectionName,
    [property: JsonPropertyName("database")] string? Database,
    [property: JsonPropertyName("collection")] string? Collection,
    [property: JsonPropertyName("connectionInScope")] bool ConnectionInScope);
