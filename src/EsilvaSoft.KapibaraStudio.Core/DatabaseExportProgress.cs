namespace EsilvaSoft.KapibaraStudio.Core;

/// <summary>Bounded status snapshot for logical export.</summary>
public sealed record DatabaseExportProgress(DatabaseExportStage Stage, int CompletedCollections,
    int TotalCollections, string? CurrentCollection, int CurrentCollectionDocuments, long TotalDocuments);
