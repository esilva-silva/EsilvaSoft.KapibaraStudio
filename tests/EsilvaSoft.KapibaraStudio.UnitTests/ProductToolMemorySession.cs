using System.Text.Json;
using EsilvaSoft.KapibaraStudio.SystemAdapters.Copilot;
using GitHub.Copilot;

namespace EsilvaSoft.KapibaraStudio.UnitTests;


internal sealed class ProductToolMemorySession(string id, bool editProposal) : ICopilotRuntimeSession
{
    private Action<SessionEvent>? _handler;
    public readonly List<(string RequestId, ToolResultObject Result)> Responses = [];
    public string SessionId => id;
    public Task<bool> RestrictBuiltInAgentsAsync(CancellationToken token) => Task.FromResult(true);
    public IDisposable Subscribe(Action<SessionEvent> handler) { _handler = handler; return new ProductToolMemorySessionSubscription(() => _handler = null); }
    public Task SendAsync(MessageOptions message, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        using var args = JsonDocument.Parse(editProposal
            ? "{\"target\":\"active_buffer\",\"edits\":[{\"old_text\":\".limit(10)\",\"new_text\":\".limit(5)\"}]}"
            : "{\"scope\":\"active\"}");
        _handler?.Invoke(new ExternalToolRequestedEvent
        {
            Data = new ExternalToolRequestedData
            {
                RequestId = "rpc-tool", SessionId = id, ToolCallId = "tool-1",
                ToolName = editProposal ? "propose_file_edit" : "get_workspace_context", Arguments = args.RootElement.Clone()
            }
        });
        return Task.CompletedTask;
    }
    public Task SubmitToolResultAsync(string requestId, ToolResultObject result, CancellationToken token)
    {
        token.ThrowIfCancellationRequested(); Responses.Add((requestId, result));
        _handler?.Invoke(new AssistantMessageDeltaEvent
        {
            Data = new AssistantMessageDeltaData { MessageId = "after-tool", DeltaContent = "synthetic tool handled" }
        });
        _handler?.Invoke(new SessionIdleEvent { Data = new SessionIdleData { Mode = SessionMode.Interactive } });
        return Task.CompletedTask;
    }
    public Task AbortAsync(CancellationToken token) => Task.CompletedTask;
    public ValueTask DisposeAsync() { _handler = null; return ValueTask.CompletedTask; }
}
