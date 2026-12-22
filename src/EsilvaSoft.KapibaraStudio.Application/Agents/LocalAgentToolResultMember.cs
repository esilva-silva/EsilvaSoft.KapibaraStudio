using System.Text.Json;
using static EsilvaSoft.KapibaraStudio.Application.Agents.LocalAgentToolResultFitter;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;

internal sealed class LocalAgentToolResultMember(JsonProperty property)
{
    public string Name { get; } = property.Name;
    public JsonElement Value { get; } = property.Value;

    /// <summary>Raw text of each item of a top-level array, or <see langword="null"/>.</summary>
    public string[]? Items { get; } = property.Value.ValueKind == JsonValueKind.Array
        ? property.Value.EnumerateArray().Select(static item => item.GetRawText()).ToArray()
        : null;

    public bool IsText { get; } = property.Value.ValueKind == JsonValueKind.String &&
        TextProperties.Contains(property.Name, StringComparer.Ordinal);

    public int Kept { get; set; }
    public string? Text { get; set; }
}
