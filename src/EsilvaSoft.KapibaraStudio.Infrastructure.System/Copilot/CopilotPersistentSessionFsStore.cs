using System.Collections.Concurrent;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using GitHub.Copilot;
using GitHub.Copilot.Rpc;
using Microsoft.Data.Sqlite;

#pragma warning disable GHCP001 // SessionFs é experimental no SDK fixado; esta implementação fica isolada.

namespace EsilvaSoft.KapibaraStudio.SystemAdapters.Copilot;

/// <summary>SessionFs durável por ID, separado do COPILOT_HOME usado pela autenticação oficial.</summary>
internal sealed class CopilotPersistentSessionFsStore : ICopilotSessionFsStore
{
    public bool IsPersistent => true;
    public void ReserveSession(string sessionId) => throw new NotSupportedException("Sessões persistentes exigem reserva no histórico do produto.");
    private readonly string _root;
    private readonly string _lockRoot;
    private readonly StringComparer _pathComparer = OperatingSystem.IsWindows()
        ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;
    private readonly ConcurrentDictionary<string, CopilotPersistentSessionFsState> _sessions = new(StringComparer.Ordinal);
    private readonly SemaphoreSlim _lifecycleGate = new(1, 1);
    private bool _disposed;

    public CopilotPersistentSessionFsStore(string rootDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(rootDirectory);
        _root = Path.GetFullPath(rootDirectory);
        _lockRoot = Path.Combine(_root, ".locks");
    }

    public static SessionFsConfig CreateConfiguration(string initialWorkingDirectory) => new()
    {
        // The process working directory is captured independently in CopilotClientOptions.
        // This virtual filesystem never mounts or opens that host directory.
        InitialWorkingDirectory = "/workspace",
        // This namespace is virtual on every host. A relative Windows state path is expanded by
        // the runtime to a drive-rooted host-shaped path, which this contained store must reject.
        SessionStatePath = "/session-state",
        Conventions = SessionFsSetProviderConventions.Posix,
        Capabilities = new SessionFsSetProviderCapabilities { Sqlite = true },
    };

    public void ConfigureSession(SessionConfigBase configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        configuration.CreateSessionFsProvider = session => CreateProvider(session.SessionId);
    }

    public CopilotPersistentSessionFsProvider CreateProvider(string sessionId)
    {
        ValidateSessionId(sessionId);
        _lifecycleGate.Wait();
        try
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            EnsureRootExists();
            var state = _sessions.GetOrAdd(sessionId, id => new CopilotPersistentSessionFsState(
                SessionDirectory(id), SessionLockPath(id), _pathComparer));
            return new CopilotPersistentSessionFsProvider(state);
        }
        finally { _lifecycleGate.Release(); }
    }

    public bool ContainsSession(string sessionId)
    {
        ValidateSessionId(sessionId);
        _lifecycleGate.Wait();
        try
        {
            if (_disposed) return false;
            return _sessions.ContainsKey(sessionId) || Directory.Exists(_root) && Directory.Exists(SessionDirectory(sessionId));
        }
        finally { _lifecycleGate.Release(); }
    }

    public ValueTask<bool> DeleteSessionAsync(string sessionId, CancellationToken cancellationToken = default) =>
        DeleteSessionAsync(sessionId, deleteNativeSession: null, cancellationToken: cancellationToken);

    public async ValueTask<bool> DeleteSessionAsync(string sessionId,
        Func<CancellationToken, Task>? deleteNativeSession, CancellationToken cancellationToken = default)
    {
        ValidateSessionId(sessionId);
        await _lifecycleGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (RootIsAbsent())
            {
                if (deleteNativeSession is not null)
                    await deleteNativeSession(cancellationToken).ConfigureAwait(false);
                return false;
            }
            Directory.CreateDirectory(_lockRoot);
            CopilotPersistentSessionPaths.EnsureNotReparsePoint(_root);
            CopilotPersistentSessionPaths.EnsureNotReparsePoint(_lockRoot);
            var directory = SessionDirectory(sessionId);
            var existed = Directory.Exists(directory) || File.Exists(directory);
            if (_sessions.TryRemove(sessionId, out var state)) await state.DisposeAsync().ConfigureAwait(false);
            using (AcquireSessionLock(sessionId))
            {
                if (existed) EnsureSessionDirectorySafe(directory);
                if (deleteNativeSession is not null)
                    await deleteNativeSession(cancellationToken).ConfigureAwait(false);
                if (!existed) return false;
                // Native deletion may complete despite cancellation; retain local state for explicit recovery.
                cancellationToken.ThrowIfCancellationRequested();
                Directory.Delete(directory, recursive: true);
            }
            return true;
        }
        finally { _lifecycleGate.Release(); }
    }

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

    private string SessionDirectory(string id) => Path.Combine(_root, Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(id))));

    private string SessionLockPath(string id) => Path.Combine(_lockRoot,
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(id))) + ".lock");

    private void EnsureRootExists()
    {
        Directory.CreateDirectory(_root);
        CopilotPersistentSessionPaths.EnsureNotReparsePoint(_root);
        Directory.CreateDirectory(_lockRoot);
        CopilotPersistentSessionPaths.EnsureNotReparsePoint(_lockRoot);
    }

    private bool RootIsAbsent()
    {
        try
        {
            var attributes = File.GetAttributes(_root);
            if ((attributes & FileAttributes.Directory) == 0)
                throw new IOException("A raiz do SessionFs existe, mas não é um diretório.");
            if ((attributes & FileAttributes.ReparsePoint) != 0)
                throw new IOException("A raiz do SessionFs não pode ser um link simbólico ou reparse point.");
            return false;
        }
        catch (FileNotFoundException) { return true; }
        catch (DirectoryNotFoundException) { return true; }
    }

    private FileStream AcquireSessionLock(string sessionId)
    {
        var lockPath = SessionLockPath(sessionId);
        if (File.Exists(lockPath)) CopilotPersistentSessionPaths.EnsureNotReparsePoint(lockPath);
        return new FileStream(lockPath, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
    }

    private static void ValidateSessionId(string id)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        if (id.Length > 128 || id.Any(char.IsControl)) throw new ArgumentException("Identificador de sessão Copilot inválido.", nameof(id));
    }

    private void EnsureSessionDirectorySafe(string directory)
    {
        var full = Path.GetFullPath(directory);
        var prefix = _root.EndsWith(Path.DirectorySeparatorChar) ? _root : _root + Path.DirectorySeparatorChar;
        if (!full.StartsWith(prefix, OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal))
            throw new IOException("Diretório SessionFs fora da raiz configurada.");
        CopilotPersistentSessionPaths.EnsureNotReparsePoint(full);
        _ = CopilotPersistentSessionPaths.EnumerateSafeTree(full).ToArray();
    }
}

#pragma warning restore GHCP001
