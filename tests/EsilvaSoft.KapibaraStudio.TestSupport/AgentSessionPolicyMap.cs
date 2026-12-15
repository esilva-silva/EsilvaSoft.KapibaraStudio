using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Application.Agents.Broker;
using EsilvaSoft.KapibaraStudio.Application.SchemaLearning;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;


namespace EsilvaSoft.KapibaraStudio.Testing;
internal sealed class AgentSessionPolicyMap : IAgentAuthorizationPolicyProvider
{
    private readonly Dictionary<Guid, AgentAuthorizationPolicySnapshot> _policies = [];

    public void Set(Guid principalId, long revision, IEnumerable<AgentPermissionGrant> grants)
    {
        lock (_policies) _policies[principalId] = AgentAuthorizationPolicySnapshot.Load(principalId, 1, revision, grants);
    }

    public Task<AgentAuthorizationPolicySnapshot?> LoadAsync(Guid principalId, CancellationToken cancellationToken)
    {
        lock (_policies) return Task.FromResult(_policies.GetValueOrDefault(principalId));
    }
}
