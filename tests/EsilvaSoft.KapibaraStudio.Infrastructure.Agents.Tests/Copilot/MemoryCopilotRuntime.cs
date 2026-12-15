using EsilvaSoft.KapibaraStudio.SystemAdapters.Copilot;
using GitHub.Copilot;

namespace EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Tests.Copilot;

internal sealed class MemoryCopilotRuntime : ICopilotRuntimeClient
{
    public int Starts;
    public int Disposals;
    public CopilotRuntimeAuthentication Authentication = new(true, "user");
    public IReadOnlyList<string> Models { get; set; } = ["synthetic-model"];
    public Exception? StartFailure { get; set; }
    public Exception? AuthenticationFailure { get; set; }
    public Exception? CreateFailure { get; set; }
    public Exception? ModelCatalogFailure { get; set; }
    public Exception? DisposalFailure { get; set; }
    public Exception? SessionDisposalFailure { get; set; }
    public Exception? SendFailure { get; set; }
    public Task? SendWait { get; set; }
    public Task? SessionDisposalWait { get; set; }
    public Task? SessionAcquisitionWait { get; set; }
    public TaskCompletionSource SessionAcquisitionStarted { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public bool SessionExists;
    public bool ResumeFails;
    public bool RestrictionSucceeds = true;
    public bool CompleteOnSend = true;
    public readonly List<SessionConfig> Creates = [];
    public readonly List<ResumeSessionConfig> Resumes = [];
    public readonly List<string> Deleted = [];
    public readonly List<MemoryCopilotSession> Sessions = [];
    public Exception? DeleteFailure { get; set; }
    public string? ReturnedSessionId { get; set; }
    public Task StartAsync(CancellationToken token)
    {
        token.ThrowIfCancellationRequested(); Starts++;
        return StartFailure is { } failure ? Task.FromException(failure) : Task.CompletedTask;
    }
    public Task<CopilotRuntimeAuthentication> GetAuthStatusAsync(CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        return AuthenticationFailure is { } failure ? Task.FromException<CopilotRuntimeAuthentication>(failure) : Task.FromResult(Authentication);
    }
    public Task<IReadOnlyList<string>> ListModelIdsAsync(CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        return ModelCatalogFailure is { } failure ? Task.FromException<IReadOnlyList<string>>(failure) : Task.FromResult(Models);
    }
    public Task<bool> HasSessionAsync(string id, CancellationToken token) => Task.FromResult(SessionExists);
    public async Task<ICopilotRuntimeSession> CreateSessionAsync(SessionConfig config, CancellationToken token)
    {
        token.ThrowIfCancellationRequested(); Creates.Add(config);
        SessionAcquisitionStarted.TrySetResult();
        // Simulate a native operation that completes despite cancellation, returning a handle the owner must close.
        if (SessionAcquisitionWait is { } wait) await wait;
        if (CreateFailure is { } failure) throw failure;
        return await NewSession(config.SessionId ?? "synthetic-session");
    }
    public async Task<ICopilotRuntimeSession> ResumeSessionAsync(string id, ResumeSessionConfig config, CancellationToken token)
    {
        token.ThrowIfCancellationRequested(); Resumes.Add(config);
        SessionAcquisitionStarted.TrySetResult();
        if (SessionAcquisitionWait is { } wait) await wait;
        if (ResumeFails) throw new IOException("synthetic resume failure");
        return await NewSession(id);
    }
    private Task<ICopilotRuntimeSession> NewSession(string id)
    {
        var session = new MemoryCopilotSession(ReturnedSessionId ?? id, RestrictionSucceeds, CompleteOnSend)
        {
            DisposalFailure = SessionDisposalFailure,
            DisposalWait = SessionDisposalWait,
            SendFailure = SendFailure,
            SendWait = SendWait,
        };
        Sessions.Add(session);
        return Task.FromResult<ICopilotRuntimeSession>(session);
    }
    public Task DeleteSessionAsync(string id, CancellationToken token)
    {
        token.ThrowIfCancellationRequested(); Deleted.Add(id);
        return DeleteFailure is { } failure ? Task.FromException(failure) : Task.CompletedTask;
    }
    public ValueTask DisposeAsync()
    {
        Disposals++;
        return DisposalFailure is { } failure ? ValueTask.FromException(failure) : ValueTask.CompletedTask;
    }
}
