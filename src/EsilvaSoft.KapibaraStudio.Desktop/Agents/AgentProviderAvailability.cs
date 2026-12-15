using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.Desktop.Agents;


/// <summary>Result of one availability check. <see cref="Code"/> is a safe code (never a message or path).</summary>
public sealed record AgentProviderAvailability(
    string ProviderId,
    AgentProviderAvailabilityState State,
    string? Code,
    DateTimeOffset CheckedAtUtc,
    bool TimedOut = false)
{
    public bool IsFailure => State is AgentProviderAvailabilityState.Failed or AgentProviderAvailabilityState.CliMissing or
        AgentProviderAvailabilityState.NotConnected or AgentProviderAvailabilityState.NotChecked;
}
