using System.Text.Json.Serialization;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;

internal sealed record CachedSchemaResponse(
    [property: JsonPropertyName("available")] bool Available,
    [property: JsonPropertyName("source")] string Source,
    [property: JsonPropertyName("reason")] string? Reason,
    [property: JsonPropertyName("observedAt")] DateTimeOffset? ObservedAt,
    [property: JsonPropertyName("freshness")] string? Freshness,
    [property: JsonPropertyName("sampleSize")] int? SampleSize,
    [property: JsonPropertyName("fields")] IReadOnlyList<CachedSchemaField> Fields,
    [property: JsonPropertyName("truncated")] bool Truncated)
{
    public static CachedSchemaResponse None(string reason) =>
        new(false, "none", reason, null, null, null, [], false);
}
