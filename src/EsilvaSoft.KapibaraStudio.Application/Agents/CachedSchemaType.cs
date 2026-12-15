using System.Text.Json.Serialization;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;

internal sealed record CachedSchemaType(
    [property: JsonPropertyName("type")] string Type,
    [property: JsonPropertyName("count")] long Count);
