namespace EsilvaSoft.KapibaraStudio.LocalAi.Core;


/// <summary>Owned by the loaded runtime and used only inside the generation lease.</summary>
public interface IChatPromptFormatter
{
    IReadOnlyList<int> RenderTokens(ModelChatPrompt prompt);
    int? ReasoningStartTokenId { get; }
    int? ReasoningEndTokenId { get; }
}
