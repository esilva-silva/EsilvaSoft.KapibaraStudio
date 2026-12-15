using System.Collections.Concurrent;
using System.Globalization;
using System.Text.Json;
using GitHub.Copilot;
using GitHub.Copilot.Rpc;
using Microsoft.Data.Sqlite;

#pragma warning disable GHCP001 // SessionFs is experimental in the pinned SDK; this isolated prototype validates its contract.

namespace EsilvaSoft.KapibaraStudio.SystemAdapters.Copilot;

/// <summary>
/// Armazenamento por sessão em memória usado quando o usuário desativa retenção de histórico.
/// O runtime oficial recebe esta implementação por meio do SessionFs experimental do SDK.
/// </summary>
internal sealed class CopilotVolatileSessionFsStore : ICopilotSessionFsStore
{
    public bool IsPersistent => false;
    public void ReserveSession(string sessionId) => CreateProvider(sessionId);
    internal const int MaxFileBytes = 4 * 1024 * 1024;
    internal const long MaxSessionFileBytes = 16 * 1024 * 1024;
    internal const long MaxSessionSqliteBytes = 16 * 1024 * 1024;
    internal const int MaxSessionFiles = 4096;
    internal const int MaxSessionDirectories = 4096;
    internal const int MaxPathLength = 4096;
    private readonly ConcurrentDictionary<string, CopilotVolatileSessionFsState> _sessions = new(StringComparer.Ordinal);
    private readonly StringComparer _pathComparer = OperatingSystem.IsWindows()
        ? StringComparer.OrdinalIgnoreCase
        : StringComparer.Ordinal;
    private bool _disposed;
    private readonly SemaphoreSlim _lifecycleGate = new(1, 1);

    public static SessionFsConfig CreateConfiguration(string initialWorkingDirectory) => new()
    {
        InitialWorkingDirectory = Path.GetFullPath(initialWorkingDirectory),
        SessionStatePath = "session-state",
        Conventions = OperatingSystem.IsWindows()
            ? SessionFsSetProviderConventions.Windows
            : SessionFsSetProviderConventions.Posix,
        Capabilities = new SessionFsSetProviderCapabilities { Sqlite = true },
    };

    public void ConfigureSession(SessionConfigBase configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        _lifecycleGate.Wait();
        try
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            configuration.CreateSessionFsProvider = session => CreateProvider(session.SessionId);
        }
        finally { _lifecycleGate.Release(); }
    }

    public CopilotVolatileSessionFsProvider CreateProvider(string sessionId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sessionId);
        _lifecycleGate.Wait();
        try
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            return new CopilotVolatileSessionFsProvider(_sessions.GetOrAdd(sessionId,
                _ => new CopilotVolatileSessionFsState(_pathComparer)));
        }
        finally { _lifecycleGate.Release(); }
    }

    public bool ContainsSession(string sessionId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sessionId);
        _lifecycleGate.Wait();
        try { return !_disposed && _sessions.ContainsKey(sessionId); }
        finally { _lifecycleGate.Release(); }
    }

    /// <summary>Descarta o filesystem e o SQLite em memória após remoção da sessão Copilot.</summary>
    public async ValueTask<bool> DeleteSessionAsync(string sessionId, Func<CancellationToken, Task>? deleteNativeSession,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sessionId);
        cancellationToken.ThrowIfCancellationRequested();
        await _lifecycleGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            // Serialize native cleanup with create/resume. Otherwise a provider can be handed out for this ID
            // during remote deletion and then become disposed when local state is removed below.
            if (deleteNativeSession is not null)
                await deleteNativeSession(cancellationToken).ConfigureAwait(false);
            // Native deletion may complete despite cancellation; retain local state for explicit recovery.
            cancellationToken.ThrowIfCancellationRequested();
            if (!_sessions.TryRemove(sessionId, out var state)) return false;
            await state.DisposeAsync().ConfigureAwait(false);
            return true;
        }
        finally { _lifecycleGate.Release(); }
    }

    public ValueTask<bool> DeleteSessionAsync(string sessionId, CancellationToken cancellationToken = default) =>
        DeleteSessionAsync(sessionId, deleteNativeSession: null, cancellationToken);

    public async ValueTask DisposeAsync()
    {
        await _lifecycleGate.WaitAsync().ConfigureAwait(false);
        try
        {
            if (_disposed) return;
            _disposed = true;
            var sessions = _sessions.ToArray();
            _sessions.Clear();
            await CopilotResourceCleanup.DisposeAllAsync(sessions.Select(item => item.Value)).ConfigureAwait(false);
        }
        finally { _lifecycleGate.Release(); }
    }

}

#pragma warning restore GHCP001
