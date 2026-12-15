namespace EsilvaSoft.KapibaraStudio.LocalAi.Core;

/// <summary>Neutral input to a model's own chat template. Content is data, never a template directive.</summary>
public sealed record ModelChatMessage(string Role, string Content);
