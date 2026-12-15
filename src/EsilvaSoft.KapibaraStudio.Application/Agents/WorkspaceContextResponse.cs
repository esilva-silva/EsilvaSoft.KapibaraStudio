using System.Text.Json.Serialization;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;

internal sealed record WorkspaceContextResponse(
    [property: JsonPropertyName("workspaceFolder"), JsonIgnore(Condition = JsonIgnoreCondition.Never)] string? WorkspaceFolder,
    [property: JsonPropertyName("activeFile"), JsonIgnore(Condition = JsonIgnoreCondition.Never)] WorkspaceActiveFile? ActiveFile,
    [property: JsonPropertyName("tab"), JsonIgnore(Condition = JsonIgnoreCondition.Never)] WorkspaceTab? Tab);
