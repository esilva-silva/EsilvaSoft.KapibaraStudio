namespace EsilvaSoft.KapibaraStudio.Application;

/// <summary>Presentation data captured for a completed workspace execution.</summary>
public sealed record WorkspaceOperationCompletionText(string StatusKey, string ProfileName, string Database);
