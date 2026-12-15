using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Copilot;
using EsilvaSoft.KapibaraStudio.SystemAdapters.Copilot;
using GitHub.Copilot;
using GitHub.Copilot.Rpc;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests.Copilot;

internal sealed class CopilotReservedProductionManualTestsDiagnosticClientDiagnosticSession(CopilotReservedProductionManualTestsDiagnosticClient owner, ICopilotRuntimeSession innerSession) : ICopilotRuntimeSession
{
    public string SessionId => innerSession.SessionId;
    public Task<bool> RestrictBuiltInAgentsAsync(CancellationToken token) => owner.Capture("restrict", () => innerSession.RestrictBuiltInAgentsAsync(token));
    public IDisposable Subscribe(Action<SessionEvent> handler) => innerSession.Subscribe(handler);
    public Task SendAsync(MessageOptions message, CancellationToken token) => owner.Capture("send", () => innerSession.SendAsync(message, token));
    public Task AbortAsync(CancellationToken token) => innerSession.AbortAsync(token);
    public Task SubmitToolResultAsync(string requestId, ToolResultObject result, CancellationToken token) => innerSession.SubmitToolResultAsync(requestId, result, token);
    public ValueTask DisposeAsync() => innerSession.DisposeAsync();
}
