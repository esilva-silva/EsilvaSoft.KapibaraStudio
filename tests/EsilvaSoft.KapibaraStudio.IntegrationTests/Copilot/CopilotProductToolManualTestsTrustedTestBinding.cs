#pragma warning disable GHCP001
using EsilvaSoft.KapibaraStudio.SystemAdapters.Copilot;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Copilot;
using EsilvaSoft.KapibaraStudio.Desktop.Agents;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;
using Avalonia.Headless;
using System.Text.Json;
using GitHub.Copilot;
using NUnit.Framework;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests.Copilot;

internal sealed class CopilotProductToolManualTestsTrustedTestBinding(AgentPrincipal principal,
    AgentOutputDataScope outputDataScope = AgentOutputDataScope.Metadata) : IAgentToolBindingProvider
{
    public int Resolutions { get; private set; }
    public Task<AgentToolBinding?> ResolveAsync(AgentSessionId sessionId, AgentTurnId turnId,
        string providerId, string toolName, CancellationToken cancellationToken)
    {
        Resolutions++;
        return Task.FromResult<AgentToolBinding?>(new AgentToolBinding(principal,
            AgentOutputDestination.ProviderExternal(providerId), outputDataScope));
    }
}
#pragma warning restore GHCP001
