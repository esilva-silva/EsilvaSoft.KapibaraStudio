using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Application.Agents.Broker;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Infrastructure;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class AgentMcpChannelProvisionerLifecycleTestMemoryAuthority : IAgentPrincipalAuthority
{
    private int _enrollments;
    public int EnrollmentCount => Volatile.Read(ref _enrollments);
    public bool FailRevocation { get; set; }
    public List<Guid> RevokedChannelIds { get; } = [];

    public Task<AgentChannelEnrollmentResult> EnrollSessionChannelAsync(CancellationToken cancellationToken = default)
    {
        var index = Interlocked.Increment(ref _enrollments);
        var channelId = index == 1 ? AgentMcpChannelProvisionerLifecycleTests.ChannelId : Guid.Parse("10000000-0000-0000-0000-000000000004");
        var principalId = index == 1 ? AgentMcpChannelProvisionerLifecycleTests.PrincipalId : Guid.Parse("20000000-0000-0000-0000-000000000005");
        return Task.FromResult(new AgentChannelEnrollmentResult(AgentChannelEnrollmentStatus.Enrolled, channelId,
            principalId, new SecretReference(Guid.Parse("30000000-0000-0000-0000-000000000003"))));
    }
    public Task<int> RevokeOrphanSessionChannelsAsync(IReadOnlyCollection<Guid> activeChannelIds,
        CancellationToken cancellationToken = default) => Task.FromResult(0);
    public Task<AgentChannelRevocationStatus> RevokeExternalChannelAsync(Guid channelId,
        CancellationToken cancellationToken = default)
    {
        RevokedChannelIds.Add(channelId);
        if (FailRevocation) throw new IOException("synthetic revocation failure");
        return Task.FromResult(AgentChannelRevocationStatus.Revoked);
    }
    public Task<AgentPrincipalIssueResult> IssueInternalAsync(CancellationToken cancellationToken = default) => throw Unexpected();
    public Task<Guid> GetInternalPrincipalIdAsync(CancellationToken cancellationToken = default) => throw Unexpected();
    public Task<AgentChannelEnrollmentResult> EnrollExternalChannelAsync(CancellationToken cancellationToken = default) => throw Unexpected();
    public Task<AgentPrincipalIssueResult> AuthenticateExternalAsync(Guid channelId, string proof, CancellationToken cancellationToken = default) => throw Unexpected();
    public Task<bool> IsCurrentAsync(AgentPrincipal principal, CancellationToken cancellationToken = default) => throw Unexpected();
    public Task<int> RecoverPendingChannelsAsync(CancellationToken cancellationToken = default) => throw Unexpected();
    private static AssertionException Unexpected() => new("Operação de autoridade inesperada no cenário.");
}
