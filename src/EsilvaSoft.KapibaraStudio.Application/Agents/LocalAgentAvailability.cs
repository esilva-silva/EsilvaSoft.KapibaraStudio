using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;


public sealed record LocalAgentAvailability(
    bool IsAvailable, LocalAgentUnavailableReason Reason, LocalAgentCapabilities Capabilities, string? ModelName = null,
    LocalModelDefinition? Model = null)
{
    /// <summary>DirectML profile plan behind this answer; unprofiled for custom packages.</summary>
    public LocalAgentProfilePlan Plan { get; init; } = LocalAgentProfilePlan.Unprofiled;
}
