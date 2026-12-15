using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using Avalonia.Headless;
using Avalonia.Controls;
using Avalonia.Styling;
using Avalonia.Threading;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Desktop;
using EsilvaSoft.KapibaraStudio.Desktop.Agents;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;
using EsilvaSoft.KapibaraStudio.Infrastructure;
using EsilvaSoft.KapibaraStudio.Infrastructure.Agents.ClaudeCode;
using EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Codex;
using EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Copilot;
using EsilvaSoft.KapibaraStudio.Infrastructure.Agents.OpenAi;
using EsilvaSoft.KapibaraStudio.Infrastructure.LocalAi;
using Microsoft.Extensions.DependencyInjection;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests;

/// <summary>Catalog with a stable cached listing that only changes on an explicit refresh, like the production one.</summary>
internal sealed class AgentChatHostTestSwitchableCatalog(IReadOnlyList<AgentProviderPresentation> initial) : IAgentProviderCatalog
{
    private IReadOnlyList<AgentProviderPresentation> _current = initial;

    public IReadOnlyList<AgentProviderPresentation>? Next { get; set; }

    public int Refreshes { get; private set; }

    public IReadOnlyList<AgentProviderPresentation> List() => _current;

    public Task RefreshAsync(CancellationToken cancellationToken)
    {
        Refreshes++;
        if (Next is { } next)
        {
            _current = [.. next];
            Next = null;
        }

        return Task.CompletedTask;
    }
}
