using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class StubPolicyRepository(AgentAuthorizationPolicySnapshot snapshot) : IAgentAuthorizationPolicyRepository
{
    public int SaveCalls { get; private set; }

    public Task<AgentAuthorizationPolicySnapshot?> LoadAsync(Guid principalId, CancellationToken cancellationToken) =>
        Task.FromResult<AgentAuthorizationPolicySnapshot?>(snapshot);

    public Task<AgentAuthorizationPolicySnapshot> SaveAsync(Guid principalId,
        IReadOnlyList<AgentPermissionGrant> grants, long expectedRevision, CancellationToken cancellationToken = default) =>
        throw CountAndFail();

    private NotSupportedException CountAndFail()
    {
        SaveCalls++;
        return new NotSupportedException();
    }
}
