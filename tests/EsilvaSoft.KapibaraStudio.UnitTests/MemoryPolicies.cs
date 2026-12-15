using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Application.Agents.Broker;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Infrastructure;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class MemoryPolicies : IAgentAuthorizationPolicyRepository
{
    private readonly Dictionary<Guid, AgentAuthorizationPolicySnapshot> _snapshots = [];
    public bool FailNextSave { get; set; }
    public List<IReadOnlyList<AgentPermissionGrant>> SavedGrants { get; } = [];

    public Task<AgentAuthorizationPolicySnapshot> SaveAsync(Guid principalId,
        IReadOnlyList<AgentPermissionGrant> grants, long expectedRevision, CancellationToken cancellationToken = default)
    {
        if (FailNextSave)
        {
            FailNextSave = false;
            throw new IOException("synthetic policy persistence failure");
        }
        var currentRevision = _snapshots.TryGetValue(principalId, out var current) ? current.Revision : 0;
        if (currentRevision != expectedRevision) throw new AgentPolicyConcurrencyException();
        var saved = AgentAuthorizationPolicySnapshot.Load(principalId, AgentAuthorizationPolicySnapshot.CurrentSchemaVersion,
            currentRevision + 1, grants);
        _snapshots[principalId] = saved;
        SavedGrants.Add(grants.ToArray());
        return Task.FromResult(saved);
    }

    public Task<AgentAuthorizationPolicySnapshot?> LoadAsync(Guid principalId, CancellationToken cancellationToken)
    {
        _snapshots.TryGetValue(principalId, out var snapshot);
        return Task.FromResult(snapshot);
    }
}
