using System.Text.Json.Serialization;

namespace EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Anthropic;


internal sealed record ToolErrorPayload(
    [property: JsonPropertyName("status")] string Status,
    [property: JsonPropertyName("error")] string Error);
