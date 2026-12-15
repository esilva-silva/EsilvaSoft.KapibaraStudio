namespace EsilvaSoft.KapibaraStudio.Infrastructure.Agents.OpenAi;


/// <summary>How the declared capabilities were verified.</summary>
public enum OpenAiCapabilityEvidence
{
    /// <summary>Offline contract with the official SDK and synthetic SSE; no real account, model or network call.</summary>
    OfflineContract,

    /// <summary>Verified with an authorized credential against the real service (recorded in the validation report).</summary>
    RealServiceHomologated,
}
