using System.Text;
using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class AgentToolRegistryTestMutablePolicyProvider(AgentAuthorizationPolicySnapshot current) : IAgentAuthorizationPolicyProvider
{
    public AgentAuthorizationPolicySnapshot Current { get; set; } = current;

    public Task<AgentAuthorizationPolicySnapshot?> LoadAsync(Guid principalId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult<AgentAuthorizationPolicySnapshot?>(Current);
    }
}
