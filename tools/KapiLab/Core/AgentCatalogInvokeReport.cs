namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;

internal sealed record AgentCatalogInvokeReport(string Schema, string EvidenceKind, bool GrantsSupported, bool MongoDocumentsAccessed,
    IReadOnlyList<InvocationCaseResult> Cases);
