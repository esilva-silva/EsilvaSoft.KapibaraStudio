namespace EsilvaSoft.KapibaraStudio.LocalAi.Core;


public sealed record ModelChatPrompt(IReadOnlyList<ModelChatMessage> Messages, string? ToolsJson = null,
    bool AddGenerationPrompt = true, bool DisableReasoning = false)
{
    /// <summary>Open the reasoning block in the generation prefix for switchable Lite packages.</summary>
    public bool OpenReasoning { get; init; }
    public int PreviousMessages { get; init; }
}
