namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;

internal sealed record ToolFormatExportFile(string File, string Sha256, int Examples, int Steps, long? PromptTokens, long? CompletionTokens, int? MaximumStepTokens);
