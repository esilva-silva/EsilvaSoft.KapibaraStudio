namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;

internal sealed record GateEvaluationRunEvidence(string Schema, string RunId, GateEvaluationRunIdentity Identity,
    bool Qualified, string Status, MetricEvidence[] Metrics);
