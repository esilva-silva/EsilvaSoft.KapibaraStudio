using System.Text.Json;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;

internal sealed record MergedEvaluationReport(string Schema, string GateSetVersion, string GateSourceHash,
    string GateArtifactSha256, GateEvaluationRunIdentity Identity, bool Qualified, bool Complete,
    bool Passed, string Outcome, IReadOnlyList<GateEvaluationReport> Reports);
