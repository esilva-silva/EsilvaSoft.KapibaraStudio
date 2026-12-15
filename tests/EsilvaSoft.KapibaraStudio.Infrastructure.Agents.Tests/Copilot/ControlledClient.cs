using System.Collections.Concurrent;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Copilot;
using EsilvaSoft.KapibaraStudio.SystemAdapters.Copilot;
using GitHub.Copilot;
using NUnit.Framework;

namespace EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Tests.Copilot;

internal sealed class ControlledClient(string name, ConcurrentQueue<string> operations) : ICopilotRuntimeClient
{
    public bool WaitForCatalog;
    public bool EmptyCatalog;
    public bool CatalogFails;
    public bool WaitForDelete;
    public TaskCompletionSource CatalogEntered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public TaskCompletionSource ReleaseCatalog { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public TaskCompletionSource DeleteEntered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public TaskCompletionSource ReleaseDelete { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public Task StartAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    public Task<CopilotRuntimeAuthentication> GetAuthStatusAsync(CancellationToken cancellationToken) =>
        Task.FromResult(new CopilotRuntimeAuthentication(true, "user"));
    public async Task<IReadOnlyList<string>> ListModelIdsAsync(CancellationToken cancellationToken)
    {
        CatalogEntered.TrySetResult();
        if (WaitForCatalog) await ReleaseCatalog.Task;
        if (CatalogFails) throw new IOException("synthetic late catalog failure");
        return EmptyCatalog ? [] : ["synthetic-model"];
    }
    public Task<bool> HasSessionAsync(string sessionId, CancellationToken cancellationToken) => Task.FromResult(true);
    public async Task DeleteSessionAsync(string sessionId, CancellationToken cancellationToken)
    {
        DeleteEntered.TrySetResult();
        if (WaitForDelete) await ReleaseDelete.Task;
    }
    public Task<ICopilotRuntimeSession> CreateSessionAsync(SessionConfig configuration, CancellationToken cancellationToken) =>
        throw new NotSupportedException();
    public Task<ICopilotRuntimeSession> ResumeSessionAsync(string sessionId, ResumeSessionConfig configuration,
        CancellationToken cancellationToken) => throw new NotSupportedException();
    public ValueTask DisposeAsync() { operations.Enqueue(name + "-closed"); return ValueTask.CompletedTask; }
}
