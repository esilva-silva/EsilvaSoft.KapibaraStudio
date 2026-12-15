using GitHub.Copilot;
using GitHub.Copilot.Rpc;

namespace EsilvaSoft.KapibaraStudio.SystemAdapters.Copilot;


internal interface ICopilotRuntimeSession : IAsyncDisposable
{
    string SessionId { get; }
    Task<bool> RestrictBuiltInAgentsAsync(CancellationToken token);
    IDisposable Subscribe(Action<SessionEvent> handler);
    Task SendAsync(MessageOptions message, CancellationToken token);
    Task AbortAsync(CancellationToken token);
    Task SubmitToolResultAsync(string requestId, ToolResultObject result, CancellationToken token);
}
