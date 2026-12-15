using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Application.Agents.Broker;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Infrastructure;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class UnusedAuthority : IAgentPrincipalAuthority
{
    public Task<AgentPrincipalIssueResult> IssueInternalAsync(CancellationToken cancellationToken = default) => throw new InvalidOperationException();
    public Task<Guid> GetInternalPrincipalIdAsync(CancellationToken cancellationToken = default) => throw new InvalidOperationException();
    public Task<AgentChannelEnrollmentResult> EnrollExternalChannelAsync(CancellationToken cancellationToken = default) => throw new InvalidOperationException();
    public Task<AgentPrincipalIssueResult> AuthenticateExternalAsync(Guid channelId, string proof, CancellationToken cancellationToken = default) => throw new InvalidOperationException();
    public Task<bool> IsCurrentAsync(AgentPrincipal principal, CancellationToken cancellationToken = default) => throw new InvalidOperationException();
    public Task<AgentChannelRevocationStatus> RevokeExternalChannelAsync(Guid channelId, CancellationToken cancellationToken = default) => throw new InvalidOperationException();
    public Task<int> RecoverPendingChannelsAsync(CancellationToken cancellationToken = default) => throw new InvalidOperationException();
}
