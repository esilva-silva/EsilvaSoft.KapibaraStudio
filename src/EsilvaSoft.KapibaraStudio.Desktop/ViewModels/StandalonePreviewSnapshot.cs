using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

internal sealed record StandalonePreviewSnapshot(
    ConnectionProfile Profile, Guid? GenerationId, string Database, string Collection,
    string SourceFile, TransferImportSchema Schema, string MappingJson, bool UseCsv, bool UseJsonArray,
    DatabaseImportDuplicatePolicy Policy);
