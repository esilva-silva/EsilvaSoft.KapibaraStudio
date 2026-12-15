using EsilvaSoft.KapibaraStudio.SystemAdapters.Copilot;
using GitHub.Copilot;
using NUnit.Framework;

namespace EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Tests.Copilot;

internal sealed class MemoryStore(bool persistent) : ICopilotSessionFsStore
{
    public int Disposals;
    public Exception? Failure { get; init; }
    public Task? Wait { get; init; }
    public TaskCompletionSource Started { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public bool IsPersistent => persistent;
    public void ReserveSession(string sessionId) => throw new NotSupportedException();
    public void ConfigureSession(SessionConfigBase configuration) => throw new NotSupportedException();
    public bool ContainsSession(string sessionId) => throw new NotSupportedException();
    public ValueTask<bool> DeleteSessionAsync(string sessionId, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();
    public ValueTask<bool> DeleteSessionAsync(string sessionId, Func<CancellationToken, Task>? deleteNativeSession,
        CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public async ValueTask DisposeAsync()
    {
        Disposals++;
        Started.TrySetResult();
        if (Wait is { } wait) await wait;
        if (Failure is { } failure) throw failure;
    }
}
