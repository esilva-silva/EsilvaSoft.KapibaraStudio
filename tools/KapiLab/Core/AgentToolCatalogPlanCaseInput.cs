using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;

public sealed record AgentToolCatalogPlanCaseInput(string Id, AgentOperationMode Mode, AgentProviderPermissions Permissions,
    bool? HasWorkspaceFolder, bool? ProductToolsAvailable, bool? NativeToolsAvailable,
    bool RequireExternalDestinationConsent = true);
