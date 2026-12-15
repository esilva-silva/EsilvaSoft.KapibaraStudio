using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.Testing;


internal sealed class MutablePolicyProvider : IAgentAuthorizationPolicyProvider
{
    private readonly object _gate = new();
    private readonly Dictionary<Guid, AgentAuthorizationPolicySnapshot> _policies = [];

    public void Set(Guid principalId, long revision, AgentPermissionGrant[] grants)
    {
        lock (_gate)
            _policies[principalId] = AgentAuthorizationPolicySnapshot.Load(principalId,
                AgentAuthorizationPolicySnapshot.CurrentSchemaVersion, revision, grants);
    }

    public Task<AgentAuthorizationPolicySnapshot?> LoadAsync(Guid principalId, CancellationToken cancellationToken)
    {
        lock (_gate) return Task.FromResult(_policies.GetValueOrDefault(principalId));
    }
}
