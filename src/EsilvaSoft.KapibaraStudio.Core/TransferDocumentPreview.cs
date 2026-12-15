namespace EsilvaSoft.KapibaraStudio.Core;

public sealed record TransferDocumentPreview(IReadOnlyList<TransferPreviewField> Fields, int SampledRows, bool HasMoreRows);
