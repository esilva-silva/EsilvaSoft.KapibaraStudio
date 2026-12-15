namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;

internal sealed record GateEvaluationResult(string Id, string Owner, bool Required, string MetricId, double? Value,
    string Operator, double? Threshold, string Status, string? EvidenceReferenceSha256, string? EvidenceArtifactSha256 = null);
