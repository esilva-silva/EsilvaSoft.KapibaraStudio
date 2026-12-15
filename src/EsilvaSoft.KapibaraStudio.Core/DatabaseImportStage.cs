namespace EsilvaSoft.KapibaraStudio.Core;

/// <summary>Reports bounded, secret-free progress for one logical database import.</summary>
public enum DatabaseImportStage
{
    Validating,
    CreatingCollections,
    ImportingDocuments,
    CreatingViews,
    CleaningUp,
    Completed,
    Failed,
    SourceValidationFailed
}
