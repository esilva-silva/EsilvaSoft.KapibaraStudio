namespace EsilvaSoft.KapibaraStudio.Core;

public sealed record StandaloneImportResult(string SourceFile, string TargetDatabase, string TargetCollection, long DocumentCount);
