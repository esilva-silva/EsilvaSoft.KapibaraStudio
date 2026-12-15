using System.Text.Json.Serialization;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;

internal sealed record CachedSchemaField(
    [property: JsonPropertyName("path")] string Path,
    [property: JsonPropertyName("types")] IReadOnlyList<CachedSchemaType> Types,
    [property: JsonPropertyName("primaryType")] string PrimaryType,
    [property: JsonPropertyName("occurrence")] double? Occurrence);
