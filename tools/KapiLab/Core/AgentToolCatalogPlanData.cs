namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;

public sealed record AgentToolCatalogPlanData(string Schema, string EvidenceKind, bool Synthetic, bool Complete, bool ToolInvocationPerformed,
    bool GrantsVerified, string ProviderId, string PlanId, string Mode, string? BlockReason,
    string[] PlannedProductTools, string AllowedConnectionScope, int AllowedConnectionCount, AgentToolCatalogPlanTool[] Tools,
    string SnapshotSha256);
