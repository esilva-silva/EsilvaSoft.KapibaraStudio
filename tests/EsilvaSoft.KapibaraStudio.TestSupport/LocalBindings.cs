using System.Collections.Concurrent;
using System.Text.Json;
using System.Threading.Channels;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;


namespace EsilvaSoft.KapibaraStudio.Testing;

internal sealed class LocalBindings(AgentPrincipal principal) : IAgentToolBindingProvider
{
    public Task<AgentToolBinding?> ResolveAsync(AgentSessionId sessionId, AgentTurnId turnId, string providerId,
        string toolName, CancellationToken cancellationToken) =>
        Task.FromResult<AgentToolBinding?>(new AgentToolBinding(principal, AgentOutputDestination.Local(),
            AgentToolOutputScopes.For(toolName) ?? AgentOutputDataScope.Metadata));
}
