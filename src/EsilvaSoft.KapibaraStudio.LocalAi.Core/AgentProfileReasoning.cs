namespace EsilvaSoft.KapibaraStudio.LocalAi.Core;


/// <summary>Reasoning a profile allows: none, a short switchable budget, or the package's full protocol.</summary>
public enum AgentProfileReasoning
{
    /// <summary>Never reasons; the turn always sends the package's disabled-generation suffix.</summary>
    None,
    /// <summary>Reasoning can be switched off; when on, each generation is capped at <see cref="AgentModelProfile.ReasoningBudgetTokens"/>.</summary>
    ShortSwitchable,
    /// <summary>The package metadata governs reasoning (toggle and budget) without an extra profile cap.</summary>
    PackageDefined,
}
