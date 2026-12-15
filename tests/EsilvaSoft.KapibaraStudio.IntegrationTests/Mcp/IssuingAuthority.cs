using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Text.Json.Nodes;
using System.Threading.Channels;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Application.Agents.Broker;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Infrastructure;
using EsilvaSoft.KapibaraStudio.Infrastructure.LocalAi;
using Microsoft.Extensions.DependencyInjection;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests.Mcp;

internal sealed class IssuingAuthority : IAgentPrincipalAuthority
{
    public AgentPrincipalIssueResult Result { get; set; } = AgentPrincipalIssueResult.Denied(AgentPrincipalIssueStatus.PolicyMissing);
    public Exception? Failure { get; set; }

    public Task<AgentPrincipalIssueResult> IssueInternalAsync(CancellationToken cancellationToken = default) =>
        Failure is { } failure ? Task.FromException<AgentPrincipalIssueResult>(failure) : Task.FromResult(Result);

    public Task<Guid> GetInternalPrincipalIdAsync(CancellationToken cancellationToken = default) => throw new NotSupportedException();

    public Task<AgentChannelEnrollmentResult> EnrollExternalChannelAsync(CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();

    public Task<AgentPrincipalIssueResult> AuthenticateExternalAsync(Guid channelId, string proof,
        CancellationToken cancellationToken = default) => throw new NotSupportedException();

    public Task<bool> IsCurrentAsync(AgentPrincipal principal, CancellationToken cancellationToken = default) =>
        Task.FromResult(true);

    public Task<AgentChannelRevocationStatus> RevokeExternalChannelAsync(Guid channelId,
        CancellationToken cancellationToken = default) => throw new NotSupportedException();

    public Task<int> RecoverPendingChannelsAsync(CancellationToken cancellationToken = default) => throw new NotSupportedException();
}
