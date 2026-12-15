using System.Text.Json.Serialization;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;

internal sealed record WorkspaceActiveFile(
    [property: JsonPropertyName("name"), JsonIgnore(Condition = JsonIgnoreCondition.Never)] string? Name,
    [property: JsonPropertyName("relativePath"), JsonIgnore(Condition = JsonIgnoreCondition.Never)] string? RelativePath,
    [property: JsonPropertyName("insideWorkspace")] bool InsideWorkspace,
    [property: JsonPropertyName("excluded")] bool Excluded);
