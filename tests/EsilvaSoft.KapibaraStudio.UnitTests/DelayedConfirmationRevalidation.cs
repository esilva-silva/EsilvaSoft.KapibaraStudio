using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Application.Agents.Broker;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Infrastructure;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class DelayedConfirmationRevalidation : IAgentPrincipalAuthority
{
    private readonly TestAgentPrincipalAuthority _inner = new();
    private int _promptReturned;

    public TaskCompletionSource RevalidationEntered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public TaskCompletionSource<bool> ReleaseRevalidation { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public void MarkPromptReturned() => Volatile.Write(ref _promptReturned, 1);

    public Task<bool> IsCurrentAsync(AgentPrincipal principal, CancellationToken cancellationToken = default)
    {
        if (Volatile.Read(ref _promptReturned) != 0)
        {
            RevalidationEntered.TrySetResult();
            return ReleaseRevalidation.Task; // Intentionally ignores cancellation to exercise the caller's bound.
        }

        return _inner.IsCurrentAsync(principal, cancellationToken);
    }

    public Task<AgentPrincipalIssueResult> IssueInternalAsync(CancellationToken cancellationToken = default) =>
        _inner.IssueInternalAsync(cancellationToken);

    public Task<Guid> GetInternalPrincipalIdAsync(CancellationToken cancellationToken = default) =>
        _inner.GetInternalPrincipalIdAsync(cancellationToken);

    public Task<AgentChannelEnrollmentResult> EnrollExternalChannelAsync(CancellationToken cancellationToken = default) =>
        _inner.EnrollExternalChannelAsync(cancellationToken);

    public Task<AgentPrincipalIssueResult> AuthenticateExternalAsync(Guid channelId, string proof,
        CancellationToken cancellationToken = default) => _inner.AuthenticateExternalAsync(channelId, proof, cancellationToken);

    public Task<AgentChannelRevocationStatus> RevokeExternalChannelAsync(Guid channelId,
        CancellationToken cancellationToken = default) => _inner.RevokeExternalChannelAsync(channelId, cancellationToken);

    public Task<int> RecoverPendingChannelsAsync(CancellationToken cancellationToken = default) =>
        _inner.RecoverPendingChannelsAsync(cancellationToken);
}
