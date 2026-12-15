namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;

internal sealed record KnowledgeCatalogSnapshotData(string Schema, KnowledgeCatalogSnapshotSource Source,
    Symbol[] Symbols, Vocabulary Vocabulary, KnowledgeCatalogSnapshotCounts Counts, string SnapshotSha256);
