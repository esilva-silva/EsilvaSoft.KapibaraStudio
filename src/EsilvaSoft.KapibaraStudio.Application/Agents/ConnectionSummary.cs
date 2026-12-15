using System.Text.Json.Serialization;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;

internal sealed record ConnectionSummary(
    [property: JsonPropertyName("id")] Guid Id,
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("readOnly")] bool ReadOnly);
