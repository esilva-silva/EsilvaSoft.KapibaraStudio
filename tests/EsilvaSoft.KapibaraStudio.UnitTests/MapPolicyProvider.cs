using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Application.Agents.Broker;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Infrastructure;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class MapPolicyProvider : IAgentAuthorizationPolicyProvider
{
    private readonly Dictionary<Guid, AgentAuthorizationPolicySnapshot> _policies = [];
    public int Calls { get; private set; }

    public void Set(Guid principalId, long revision, AgentPermissionGrant[] grants) =>
        _policies[principalId] = AgentAuthorizationPolicySnapshot.Load(principalId,
            AgentAuthorizationPolicySnapshot.CurrentSchemaVersion, revision, grants);

    public Task<AgentAuthorizationPolicySnapshot?> LoadAsync(Guid principalId, CancellationToken cancellationToken)
    {
        Calls++;
        return Task.FromResult(_policies.GetValueOrDefault(principalId));
    }
}
