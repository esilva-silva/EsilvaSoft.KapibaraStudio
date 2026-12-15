namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;

public sealed record AgentPlanSnapshotData(string Schema, string EvidenceKind, bool Synthetic, bool ToolInvocationPerformed,
    AgentPlanSnapshotCaseResult[] Cases);
