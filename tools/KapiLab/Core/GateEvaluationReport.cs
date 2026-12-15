namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;

internal sealed record GateEvaluationReport(string Schema, string GateSetVersion, string GateSourceHash,
    string GateArtifactSha256, string RunId, GateEvaluationRunIdentity Identity, bool Qualified, bool Complete, bool Passed, string Outcome,
    IReadOnlyList<GateEvaluationResult> Gates);
