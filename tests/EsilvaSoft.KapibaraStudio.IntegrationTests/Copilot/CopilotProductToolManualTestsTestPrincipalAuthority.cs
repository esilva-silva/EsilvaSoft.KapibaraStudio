#pragma warning disable GHCP001
using EsilvaSoft.KapibaraStudio.SystemAdapters.Copilot;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Copilot;
using EsilvaSoft.KapibaraStudio.Desktop.Agents;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;
using Avalonia.Headless;
using System.Text.Json;
using GitHub.Copilot;
using NUnit.Framework;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests.Copilot;

internal sealed class CopilotProductToolManualTestsTestPrincipalAuthority : IAgentPrincipalAuthority
{
    public Task<bool> IsCurrentAsync(AgentPrincipal principal, CancellationToken cancellationToken = default) =>
        Task.FromResult(true);
    public Task<AgentPrincipalIssueResult> IssueInternalAsync(CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();
    public Task<Guid> GetInternalPrincipalIdAsync(CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();
    public Task<AgentChannelEnrollmentResult> EnrollExternalChannelAsync(CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();
    public Task<AgentPrincipalIssueResult> AuthenticateExternalAsync(Guid channelId, string proof,
        CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public Task<AgentChannelRevocationStatus> RevokeExternalChannelAsync(Guid channelId,
        CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public Task<int> RecoverPendingChannelsAsync(CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();
}
#pragma warning restore GHCP001
