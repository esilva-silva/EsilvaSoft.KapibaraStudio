using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;

/// <summary>One synthetic policy case. Consent and platform facts are test inputs, not stored user grants.</summary>
public sealed record AgentPlanSnapshotCaseInput(
    string Id,
    AgentOperationMode Mode,
    AgentProviderPermissions Permissions,
    bool HasWorkspaceFolder,
    bool ProductToolsAvailable,
    bool NativeToolsAvailable,
    bool RequireExternalDestinationConsent = true);
