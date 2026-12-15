using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Desktop.Agents;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class AgentProviderAvailabilityServiceTestCatalog(params string[] ids) : IAgentProviderCatalog
{
    private readonly IReadOnlyList<AgentProviderPresentation> _items = ids.Select(id => new AgentProviderPresentation(
        id, id, AgentDataDestinationKind.External, true, ["model"], [AgentAuthenticationMethod.OfficialCliDelegated],
        AgentProviderAuthState.Configured)).ToArray();

    public int RefreshCalls { get; private set; }
    public List<string> RefreshedProviders { get; } = [];
    public string? NextUnavailableCode { get; init; }
    public IReadOnlyList<AgentProviderPresentation> List() => _items;
    public Task RefreshAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    public Task RefreshProviderAsync(string providerId, CancellationToken cancellationToken)
    {
        RefreshCalls++;
        RefreshedProviders.Add(providerId);
        if (NextUnavailableCode is { } code && _items.FirstOrDefault(item => item.ProviderId == providerId) is { } existing)
        {
            var index = Array.FindIndex((AgentProviderPresentation[])_items, item => item.ProviderId == providerId);
            ((AgentProviderPresentation[])_items)[index] = existing with
            {
                IsAvailable = false,
                UnavailableReason = code,
            };
        }
        return Task.CompletedTask;
    }
}
