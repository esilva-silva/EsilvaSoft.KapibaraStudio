namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;

internal sealed record KnowledgeCatalogSnapshotSource(string LanguageFile, string LanguageSha256, string? IdeCommit, bool? IdeDirty);
