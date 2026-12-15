using System.Text.Json;
using EsilvaSoft.KapibaraStudio.SystemAdapters.Copilot;
using GitHub.Copilot;

namespace EsilvaSoft.KapibaraStudio.UnitTests;


internal sealed class MemoryProductToolStorage(bool persistent) : ICopilotSessionFsStore
{
    private readonly HashSet<string> _ids = new(StringComparer.Ordinal);
    public bool IsPersistent => persistent;
    public void ReserveSession(string sessionId) => _ids.Add(sessionId);
    public void ConfigureSession(SessionConfigBase configuration) { }
    public bool ContainsSession(string sessionId) => _ids.Contains(sessionId);
    public ValueTask<bool> DeleteSessionAsync(string sessionId, CancellationToken cancellationToken = default) => ValueTask.FromResult(_ids.Remove(sessionId));
    public async ValueTask<bool> DeleteSessionAsync(string sessionId, Func<CancellationToken, Task>? deleteNativeSession,
        CancellationToken cancellationToken = default)
    {
        if (deleteNativeSession is not null) await deleteNativeSession(cancellationToken);
        return await DeleteSessionAsync(sessionId, cancellationToken);
    }
    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}
