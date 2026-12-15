using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

/// <summary>Issues only the fixture principal from its simulated anchor; no external enrollment or credentials.</summary>
internal sealed class MemoryAuthority : IAgentPrincipalAuthority
{
    private readonly Guid _principalId = Guid.NewGuid();
    public MemoryAgentPolicyRepository Policies { get; } = new();

    public Task<Guid> GetInternalPrincipalIdAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(_principalId);
    }

    public async Task<AgentPrincipalIssueResult> IssueInternalAsync(CancellationToken cancellationToken = default)
    {
        var snapshot = await Policies.LoadAsync(_principalId, cancellationToken);
        return snapshot is { IsValid: true }
            ? AgentPrincipalIssueResult.Issued(new AgentPrincipal(_principalId, AgentPrincipalOrigin.Internal, snapshot.Revision))
            : AgentPrincipalIssueResult.Denied(snapshot is null ? AgentPrincipalIssueStatus.PolicyMissing : AgentPrincipalIssueStatus.Corrupt);
    }

    public Task<bool> IsCurrentAsync(AgentPrincipal principal, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();
    public Task<AgentChannelEnrollmentResult> EnrollExternalChannelAsync(CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();
    public Task<AgentPrincipalIssueResult> AuthenticateExternalAsync(Guid channelId, string proof, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();
    public Task<AgentChannelRevocationStatus> RevokeExternalChannelAsync(Guid channelId, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();
    public Task<int> RecoverPendingChannelsAsync(CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();
}
