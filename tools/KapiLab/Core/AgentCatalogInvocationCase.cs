namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;

internal sealed record AgentCatalogInvocationCase(string Id, string ToolName, string ExpectedStatus, string? ExpectedErrorCode);
