using System.Text;
using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class CountingPolicyProvider(AgentAuthorizationPolicySnapshot policy) : IAgentAuthorizationPolicyProvider
{
    public int LoadCalls { get; private set; }
    public Task<AgentAuthorizationPolicySnapshot?> LoadAsync(Guid principalId, CancellationToken cancellationToken)
    {
        LoadCalls++;
        return Task.FromResult<AgentAuthorizationPolicySnapshot?>(policy);
    }
}
