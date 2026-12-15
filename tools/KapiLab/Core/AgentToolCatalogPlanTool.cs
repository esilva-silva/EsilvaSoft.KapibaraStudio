namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;

public sealed record AgentToolCatalogPlanTool(string Name, int Version, string Risk, string[] RequiredPermissions,
    string? Stage, bool IsSessionTool, string ConfirmationCategory, string? OutputScope,
    string? InputSchemaJson, string? OutputSchemaJson, string? InputSchemaSha256, string? OutputSchemaSha256);
