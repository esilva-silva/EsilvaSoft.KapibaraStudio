using System.Text.Json.Serialization;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;

internal sealed record ListConnectionsResponse(
    [property: JsonPropertyName("connections")] IReadOnlyList<ConnectionSummary> Connections,
    [property: JsonPropertyName("truncated")] bool Truncated);
