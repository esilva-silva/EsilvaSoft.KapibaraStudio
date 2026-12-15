using System.Text.Json.Serialization;
using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;

internal sealed record IndexesResponse(
    [property: JsonPropertyName("indexes")] IReadOnlyList<AgentMongoIndexSummary> Indexes,
    [property: JsonPropertyName("truncated")] bool Truncated,
    [property: JsonPropertyName("truncationReason"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    string? TruncationReason);
