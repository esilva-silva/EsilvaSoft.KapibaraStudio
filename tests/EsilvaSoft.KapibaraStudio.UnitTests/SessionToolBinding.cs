using EsilvaSoft.KapibaraStudio.SystemAdapters.Copilot;
using Avalonia.Headless;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Desktop.Agents;
using EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Copilot;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;
using NUnit.Framework;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class SessionToolBinding(AgentPrincipal principal, bool deny) : IAgentToolBindingProvider
{
    public int Resolutions { get; private set; }
    public Task<AgentToolBinding?> ResolveAsync(AgentSessionId sessionId, AgentTurnId turnId,
        string providerId, string toolName, CancellationToken cancellationToken)
    {
        Resolutions++;
        return Task.FromResult<AgentToolBinding?>(deny ? null : new AgentToolBinding(principal,
            AgentOutputDestination.ProviderExternal(providerId), AgentOutputDataScope.Metadata));
    }
}
