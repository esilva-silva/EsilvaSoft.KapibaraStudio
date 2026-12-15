using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.Desktop.Agents;

/// <summary>Availability of a provider as shown on the panel status line.</summary>
public enum AgentProviderAvailabilityState
{
    /// <summary>Nothing checked yet (automatic checks never run for providers whose check reads the vault).</summary>
    NotChecked,
    Checking,
    Available,

    /// <summary>Installed but signed out, or no key configured.</summary>
    NotConnected,

    /// <summary>The official CLI is missing, too old or unusable.</summary>
    CliMissing,

    /// <summary>The check failed or timed out; "Tentar novamente" is offered.</summary>
    Failed,
}
