namespace EsilvaSoft.KapibaraStudio.Core;

public sealed record DatabaseImportProgress(
    DatabaseImportStage Stage,
    string? CurrentCollection,
    int CompletedCollections,
    int TotalCollections,
    long ProcessedDocuments,
    long TotalDocuments,
    long InsertedDocuments,
    long ModifiedDocuments,
    long IgnoredDocuments,
    long FailedDocuments,
    bool OutcomeMayBePartial = false);
