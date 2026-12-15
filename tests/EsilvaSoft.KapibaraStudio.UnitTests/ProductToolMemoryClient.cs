using System.Text.Json;
using EsilvaSoft.KapibaraStudio.SystemAdapters.Copilot;
using GitHub.Copilot;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class ProductToolMemoryClient(bool editProposal) : ICopilotRuntimeClient
{
    public readonly List<ProductToolMemorySession> Sessions = [];
    public Task StartAsync(CancellationToken token) { token.ThrowIfCancellationRequested(); return Task.CompletedTask; }
    public Task<CopilotRuntimeAuthentication> GetAuthStatusAsync(CancellationToken token) => Task.FromResult(new CopilotRuntimeAuthentication(true, "user"));
    public Task<IReadOnlyList<string>> ListModelIdsAsync(CancellationToken token) => Task.FromResult<IReadOnlyList<string>>(["fake-model"]);
    public Task<bool> HasSessionAsync(string id, CancellationToken token) => Task.FromResult(false);
    public Task<ICopilotRuntimeSession> CreateSessionAsync(SessionConfig config, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        var session = new ProductToolMemorySession(config.SessionId ?? "synthetic-session", editProposal);
        Sessions.Add(session);
        return Task.FromResult<ICopilotRuntimeSession>(session);
    }
    public Task<ICopilotRuntimeSession> ResumeSessionAsync(string id, ResumeSessionConfig config, CancellationToken token) =>
        throw new InvalidOperationException("Only fresh synthetic sessions are expected.");
    public Task DeleteSessionAsync(string id, CancellationToken token) => Task.CompletedTask;
    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}
