using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests.Mcp;

/// <summary>Delegates to the real authority and counts authentication attempts reaching it.</summary>
internal sealed class McpBrokerFixtureCountingAuthority(IAgentPrincipalAuthority inner) : IAgentPrincipalAuthority
{
    private int _authentications;
    public int Authentications => Volatile.Read(ref _authentications);

    public Task<AgentPrincipalIssueResult> AuthenticateExternalAsync(Guid channelId, string proof,
        CancellationToken cancellationToken = default)
    {
        Interlocked.Increment(ref _authentications);
        return inner.AuthenticateExternalAsync(channelId, proof, cancellationToken);
    }

    public Task<bool> IsCurrentAsync(AgentPrincipal principal, CancellationToken cancellationToken = default) =>
        inner.IsCurrentAsync(principal, cancellationToken);

    public Task<AgentPrincipalIssueResult> IssueInternalAsync(CancellationToken cancellationToken = default) =>
        inner.IssueInternalAsync(cancellationToken);

    public Task<Guid> GetInternalPrincipalIdAsync(CancellationToken cancellationToken = default) =>
        inner.GetInternalPrincipalIdAsync(cancellationToken);

    public Task<AgentChannelEnrollmentResult> EnrollExternalChannelAsync(CancellationToken cancellationToken = default) =>
        inner.EnrollExternalChannelAsync(cancellationToken);

    public Task<AgentChannelRevocationStatus> RevokeExternalChannelAsync(Guid channelId,
        CancellationToken cancellationToken = default) => inner.RevokeExternalChannelAsync(channelId, cancellationToken);

    public Task<int> RecoverPendingChannelsAsync(CancellationToken cancellationToken = default) =>
        inner.RecoverPendingChannelsAsync(cancellationToken);
}
