using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Copilot;
using EsilvaSoft.KapibaraStudio.SystemAdapters.Copilot;
using GitHub.Copilot;
using GitHub.Copilot.Rpc;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests.Copilot;

internal sealed class CopilotReservedProductionManualTestsDiagnosticClient(ICopilotRuntimeClient inner) : ICopilotRuntimeClient
{
    public string Stage { get; private set; } = "pending";
    public Exception? Failure { get; private set; }
    public async Task<T> Capture<T>(string stage, Func<Task<T>> operation)
    {
        Stage = stage;
        try { return await operation(); }
        catch (Exception exception) { Failure = exception; throw; }
    }
    public async Task Capture(string stage, Func<Task> operation) =>
        await Capture(stage, async () => { await operation(); return true; });
    public Task StartAsync(CancellationToken token) => Capture("start", () => inner.StartAsync(token));
    public Task<CopilotRuntimeAuthentication> GetAuthStatusAsync(CancellationToken token) => Capture("auth", () => inner.GetAuthStatusAsync(token));
    public Task<IReadOnlyList<string>> ListModelIdsAsync(CancellationToken token) => Capture("models", () => inner.ListModelIdsAsync(token));
    public Task<bool> HasSessionAsync(string id, CancellationToken token) => Capture("metadata", () => inner.HasSessionAsync(id, token));
    public async Task<ICopilotRuntimeSession> CreateSessionAsync(SessionConfig config, CancellationToken token) =>
        new CopilotReservedProductionManualTestsDiagnosticClientDiagnosticSession(this, await Capture("create", () => inner.CreateSessionAsync(config, token)));
    public async Task<ICopilotRuntimeSession> ResumeSessionAsync(string id, ResumeSessionConfig config, CancellationToken token) =>
        new CopilotReservedProductionManualTestsDiagnosticClientDiagnosticSession(this, await Capture("resume", () => inner.ResumeSessionAsync(id, config, token)));
    public Task DeleteSessionAsync(string id, CancellationToken token) => inner.DeleteSessionAsync(id, token);
    public ValueTask DisposeAsync() => inner.DisposeAsync();
}
