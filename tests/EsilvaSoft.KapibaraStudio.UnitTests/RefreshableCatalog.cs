using Avalonia.Headless;
using Avalonia.Threading;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Desktop.Agents;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class RefreshableCatalog(params AgentProviderPresentation[] providers) : IAgentProviderCatalog
{
    private readonly List<AgentProviderPresentation> _providers = [.. providers];
    public int Refreshes { get; private set; }
    public Func<AgentProviderPresentation, AgentProviderPresentation>? OnRefresh { get; set; }

    public IReadOnlyList<AgentProviderPresentation> List() => [.. _providers];

    public Task RefreshAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Refreshes++;
        if (OnRefresh is { } refresh)
            for (var index = 0; index < _providers.Count; index++)
                _providers[index] = refresh(_providers[index]);
        return Task.CompletedTask;
    }
}
