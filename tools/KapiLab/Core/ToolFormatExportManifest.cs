namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;

internal sealed record ToolFormatExportManifest(string Schema, string DatasetSchema, string Contract, string ToolContract, string Profile, string HeldOutDomain,
    int SkippedSteps, IReadOnlyList<ToolFormatExportFile> Files, ToolFormatExportTokenizer? Tokenizer);
