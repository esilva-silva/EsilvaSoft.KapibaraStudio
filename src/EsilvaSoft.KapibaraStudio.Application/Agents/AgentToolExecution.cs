using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using static EsilvaSoft.KapibaraStudio.Application.Agents.AgentToolValidation;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;

internal sealed class AgentToolExecution(IAgentPrincipalAuthority? principalAuthority)
{
    private readonly AsyncLocal<AgentToolInvocationLease?> _activeQuotaLease = new();

    internal async Task<AgentToolInvocationResult?> CheckPrincipalCurrentAsync(
        AgentPrincipal principal, CancellationToken cancellationToken)
    {
        if (principalAuthority is null)
            return AgentToolInvocationResult.Failure(PermissionDenied, AgentAuditDecisionReason.PolicyUnavailable);
        try
        {
            return await AwaitWithCancellationAsync(principalAuthority.IsCurrentAsync(principal, cancellationToken),
                cancellationToken).ConfigureAwait(false)
                ? null
                : AgentToolInvocationResult.Failure(PermissionDenied, AgentAuditDecisionReason.PermissionMissing);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
        catch
        {
            cancellationToken.ThrowIfCancellationRequested();
            return AgentToolInvocationResult.Failure(PermissionDenied, AgentAuditDecisionReason.PolicyUnavailable);
        }
    }

    internal AgentToolInvocationLease? ActiveLease
    {
        get => _activeQuotaLease.Value;
        set => _activeQuotaLease.Value = value;
    }

    internal async Task<T> AwaitWithCancellationAsync<T>(Task<T> operation, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(operation);
        try
        {
            return await operation.WaitAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            HoldQuotaUntilCompletion(operation);

            throw;
        }
    }

    internal async Task AwaitWithCancellationAsync(Task operation, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(operation);
        try
        {
            await operation.WaitAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            HoldQuotaUntilCompletion(operation);
            throw;
        }
    }

    private void HoldQuotaUntilCompletion(Task operation)
    {
        if (_activeQuotaLease.Value is { } lease)
            lease.HoldUntil(operation);
        else
            _ = operation.ContinueWith(static completed => _ = completed.Exception,
                CancellationToken.None,
                TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.ExecuteSynchronously,
                TaskScheduler.Default);
    }
}
