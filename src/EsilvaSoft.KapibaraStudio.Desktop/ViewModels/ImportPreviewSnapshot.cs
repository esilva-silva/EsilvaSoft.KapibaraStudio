using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

internal sealed record ImportPreviewSnapshot(ConnectionProfile Profile, Guid? GenerationId, string Database,
    string SourceDirectory, DatabaseImportDuplicatePolicy Policy, bool RestoreDefinitions,
    DatabaseImportPreview? Plan);
