namespace EsilvaSoft.KapibaraStudio.LocalAi.Core;


/// <summary>Model-owned reasoning protocol. Text is transient unless a separate retention policy permits it.</summary>
public sealed record LocalModelReasoningMetadata(
    bool Supported, string Format, int StartTokenId, int EndTokenId, bool DefaultEnabled,
    string Toggle, string DisabledGenerationSuffix, LocalModelReasoningBudget? BudgetTokens,
    int? TurnBudgetTokens, string? OnBudgetExceeded, string? ForceCloseText,
    string? History, string TemplateSha256);
