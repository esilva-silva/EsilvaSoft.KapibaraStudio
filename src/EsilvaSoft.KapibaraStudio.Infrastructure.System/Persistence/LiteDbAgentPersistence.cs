using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using LiteDB;

namespace EsilvaSoft.KapibaraStudio.Infrastructure;

internal sealed class LiteDbAgentPersistence(LiteDbWorkspaceAccess access)
{
    internal static AgentPersistenceResult<T> StoredDocumentFailure<T>(AgentStoredDocumentState state) =>
        state == AgentStoredDocumentState.UnsupportedVersion
            ? AgentPersistenceResult.Failure<T>(AgentPersistenceStatus.UnsupportedVersion, "FormatVersionUnsupported")
            : AgentPersistenceResult.Failure<T>(AgentPersistenceStatus.Unreadable, "DocumentUnreadable");

    /// <summary>
    /// Runs one agent facet operation on the shared worker/gate and turns store failures (I/O, locked or corrupt file,
    /// disposed owner) into a visible <see cref="AgentPersistenceStatus.Failed"/>. Cancellation is not a failure: it
    /// propagates. No message or path is copied into the result.
    /// </summary>
    internal async Task<AgentPersistenceResult<T>> RunAsync<T>(
        Func<AgentPersistenceResult<T>> action, CancellationToken cancellationToken)
    {
        try
        {
            return await access.RunAsync(() =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                return action();
            }, cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception) when (exception is LiteException or IOException or UnauthorizedAccessException or
                                              ObjectDisposedException or InvalidOperationException or InvalidDataException or
                                              NotSupportedException or FormatException)
        {
            return AgentPersistenceResult.Failure<T>(AgentPersistenceStatus.Failed, "StoreFailed");
        }
    }
}
