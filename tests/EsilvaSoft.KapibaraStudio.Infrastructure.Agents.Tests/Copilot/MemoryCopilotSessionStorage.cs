using EsilvaSoft.KapibaraStudio.SystemAdapters.Copilot;
using GitHub.Copilot;

namespace EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Tests.Copilot;


internal sealed class MemoryCopilotSessionStorage(bool persistent) : ICopilotSessionFsStore
{
    private readonly HashSet<string> _sessions = new(StringComparer.Ordinal);
    public bool IsPersistent => persistent;
    public int Configurations;
    public int Disposals;
    public Exception? DisposalFailure { get; set; }
    public void ReserveSession(string sessionId) => _sessions.Add(sessionId);
    public void ConfigureSession(SessionConfigBase configuration) => Configurations++;
    public bool ContainsSession(string sessionId) => _sessions.Contains(sessionId);
    public ValueTask<bool> DeleteSessionAsync(string sessionId, CancellationToken cancellationToken = default) => ValueTask.FromResult(_sessions.Remove(sessionId));
    public async ValueTask<bool> DeleteSessionAsync(string sessionId, Func<CancellationToken, Task>? deleteNativeSession,
        CancellationToken cancellationToken = default)
    {
        if (deleteNativeSession is not null) await deleteNativeSession(cancellationToken);
        return await DeleteSessionAsync(sessionId, cancellationToken);
    }
    public ValueTask DisposeAsync()
    {
        Disposals++;
        return DisposalFailure is { } failure ? ValueTask.FromException(failure) : ValueTask.CompletedTask;
    }
}
