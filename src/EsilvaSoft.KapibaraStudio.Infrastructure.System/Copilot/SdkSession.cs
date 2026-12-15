using GitHub.Copilot;
using GitHub.Copilot.Rpc;

namespace EsilvaSoft.KapibaraStudio.SystemAdapters.Copilot;

internal sealed class SdkSession(CopilotSession session) : ICopilotRuntimeSession
{
    public string SessionId => session.SessionId;
    public async Task<bool> RestrictBuiltInAgentsAsync(CancellationToken token) =>
        (await session.Rpc.Options.UpdateAsync(includedBuiltinAgents: [], cancellationToken: token).ConfigureAwait(false)).Success;
    public IDisposable Subscribe(Action<SessionEvent> handler) => session.On<SessionEvent>(handler);
    public async Task SendAsync(MessageOptions message, CancellationToken token) => await session.SendAsync(message, token).ConfigureAwait(false);
    public async Task AbortAsync(CancellationToken token) => await session.AbortAsync(token).ConfigureAwait(false);
    public async Task SubmitToolResultAsync(string requestId, ToolResultObject result, CancellationToken token) =>
        await session.Rpc.Tools.HandlePendingToolCallAsync(requestId, result, null, token).ConfigureAwait(false);
    public ValueTask DisposeAsync() => session.DisposeAsync();
}
