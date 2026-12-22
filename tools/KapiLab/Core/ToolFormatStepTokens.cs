namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;

/// <summary>Tokens of one exported step: the rendered prompt and the completion with its end-of-turn token.</summary>
internal sealed record ToolFormatStepTokens(int Prompt, int Completion);
