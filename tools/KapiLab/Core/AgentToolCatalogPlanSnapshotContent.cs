namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;

internal sealed record AgentToolCatalogPlanSnapshotContent(string Schema, string EvidenceKind, bool Synthetic, bool Complete,
    bool ToolInvocationPerformed, bool GrantsVerified, string ProviderId, string PlanId, string Mode, string? BlockReason,
    string[] PlannedProductTools, string AllowedConnectionScope, int AllowedConnectionCount, AgentToolCatalogPlanTool[] Tools);
