namespace EsilvaSoft.KapibaraStudio.Core;

/// <summary>
/// Read-only logical package plan. The opaque fingerprint binds the profile generation, package content,
/// destination database and policy to the destination namespace set observed during preview.
/// </summary>
public sealed record DatabaseImportPreview(
    string TargetDatabase,
    DatabaseImportDuplicatePolicy DuplicatePolicy,
    bool RestoreDefinitions,
    IReadOnlyList<DatabaseImportPreviewItem> Items,
    IReadOnlyList<string> DestinationNamespaces,
    bool DestinationIsEmpty,
    long TotalDocuments,
    string Fingerprint,
    bool DestinationCanBeUpsertedInto = false)
{
    public bool CanImport => DestinationIsEmpty
        || (DuplicatePolicy == DatabaseImportDuplicatePolicy.Upsert
            && !RestoreDefinitions
            && DestinationCanBeUpsertedInto);
}
