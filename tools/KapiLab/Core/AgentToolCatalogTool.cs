using System.Text.Json;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;

public sealed record AgentToolCatalogTool(string Name, int Version, string Risk, string[] RequiredPermissions,
    string? InputSchemaJson, string? OutputSchemaJson, string? InputSchemaSha256, string? OutputSchemaSha256,
    string? Description = null, string? ConfirmationCategory = null, string? OutputScope = null,
    AgentToolInvocationQuotas? Quotas = null, int? MaxResultBytes = null, string[]? Modes = null, string[]? ErrorCodes = null)
{
    public JsonElement? InputSchema => InputSchemaJson is null ? null : JsonSerializer.Deserialize<JsonElement>(InputSchemaJson);
    public JsonElement? OutputSchema => OutputSchemaJson is null ? null : JsonSerializer.Deserialize<JsonElement>(OutputSchemaJson);
}
