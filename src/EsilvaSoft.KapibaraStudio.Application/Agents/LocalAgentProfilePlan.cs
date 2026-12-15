using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;

/// <summary>The agent profile and package a turn will use, or why the DirectML agent is unavailable.</summary>
public sealed record LocalAgentProfilePlan(AgentProfileSelection Selection, string? FolderName)
{
    /// <summary>
    /// False when neither the agent model nor the preferences name a DirectML agent profile (a custom or development
    /// package): the agent then keeps the package's own limits, exactly as before the profiles existed.
    /// </summary>
    public bool IsProfiled { get; init; } = true;

    public AgentModelProfile? Profile => Selection.Profile;
    public bool IsAvailable => !IsProfiled || Selection.IsAvailable;

    public static LocalAgentProfilePlan Unprofiled { get; } = new(new AgentProfileSelection(), null) { IsProfiled = false };
}
