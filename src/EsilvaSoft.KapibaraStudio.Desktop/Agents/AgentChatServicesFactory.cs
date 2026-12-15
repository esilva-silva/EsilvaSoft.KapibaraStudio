using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.Desktop.Agents;


/// <summary>
/// Deferred source of <see cref="AgentChatServices"/>. The composition root supplies a factory that resolves the runtime
/// and ports; nothing is resolved until the chat panel is opened for the first time by an explicit user action, so the
/// IDE starts without composing the runtime, touching the vault or the network (AC-15). A failing factory degrades to
/// <see cref="AgentChatServices.Unavailable"/> instead of breaking the workspace.
/// </summary>
public sealed class AgentChatServicesFactory(Func<AgentChatServices> create, AgentProviderAvailabilityService? startupAvailability = null)
{
    public ICopilotCliConfiguration? CopilotCliConfiguration { get; init; }
    private readonly Func<AgentChatServices> _create = create ?? throw new ArgumentNullException(nameof(create));
    private readonly AgentProviderAvailabilityService? _startupAvailability = startupAvailability;
    private readonly object _gate = new();
    private AgentChatServices? _services;

    /// <summary>Whether the services were already requested (for startup-without-I/O evidence).</summary>
    public bool IsCreated
    {
        get
        {
            lock (_gate)
            {
                return _services is not null;
            }
        }
    }

    public AgentChatServices GetServices()
    {
        lock (_gate)
        {
            if (_services is not null)
            {
                return _services;
            }

            try
            {
                _services = _create() ?? AgentChatServices.Unavailable;
            }
            catch (Exception)
            {
                // Composition defect: the chat is shown as unavailable; the IDE keeps working.
                _services = AgentChatServices.Unavailable;
            }

            return _services;
        }
    }

    /// <summary>Checks only a valid, restored provider selection without creating the chat ViewModel or opening its panel.</summary>
    public async Task InitializeSavedProviderAsync(string? providerId)
    {
        if (string.IsNullOrWhiteSpace(providerId)) return;
        if (_startupAvailability is null) return;
        try
        {
            await _startupAvailability.InitializeSavedProviderAsync(providerId).ConfigureAwait(false);
        }
        catch (Exception)
        {
            // Startup account discovery is best effort; retry remains available from the provider UI.
        }
    }
}
