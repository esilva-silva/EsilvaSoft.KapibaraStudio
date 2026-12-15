using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Copilot;
using EsilvaSoft.KapibaraStudio.SystemAdapters.Copilot;
using GitHub.Copilot;
using NUnit.Framework;

namespace EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Tests.Copilot;

internal sealed class AccountClient : ICopilotRuntimeClient
{
    public CopilotRuntimeAuthentication Authentication = new(true, "user");
    public TaskCompletionSource AuthenticationEntered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public TaskCompletionSource? AuthenticationWait;
    public int CatalogCalls;
    public TaskCompletionSource CatalogEntered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public TaskCompletionSource? CatalogWait;
    public bool FailCatalog;
    public int Disposals;
    public Task StartAsync(CancellationToken token) => Task.CompletedTask;
    public async Task<CopilotRuntimeAuthentication> GetAuthStatusAsync(CancellationToken token)
    {
        if (AuthenticationWait is { } wait)
        {
            AuthenticationEntered.TrySetResult();
            await wait.Task;
        }
        return Authentication;
    }
    public async Task<IReadOnlyList<string>> ListModelIdsAsync(CancellationToken token)
    {
        CatalogCalls++;
        CatalogEntered.TrySetResult();
        if (CatalogWait is { } wait) await wait.Task;
        if (FailCatalog) throw new IOException("synthetic catalog failure");
        return ["synthetic-model"];
    }
    public Task<bool> HasSessionAsync(string id, CancellationToken token) => throw new NotSupportedException();
    public Task DeleteSessionAsync(string id, CancellationToken token) => throw new NotSupportedException();
    public Task<ICopilotRuntimeSession> CreateSessionAsync(SessionConfig config, CancellationToken token) => throw new NotSupportedException();
    public Task<ICopilotRuntimeSession> ResumeSessionAsync(string id, ResumeSessionConfig config, CancellationToken token) => throw new NotSupportedException();
    public ValueTask DisposeAsync() { Disposals++; return ValueTask.CompletedTask; }
}
