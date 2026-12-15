using EsilvaSoft.KapibaraStudio.SystemAdapters.Copilot;
using GitHub.Copilot;

namespace EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Tests.Copilot;

internal sealed class MemoryCopilotSession(string id, bool restrictionSucceeds, bool completeOnSend) : ICopilotRuntimeSession
{
    private Action<SessionEvent>? _handler;
    public readonly List<string> Operations = [];
    public string SessionId => id;
    public int Aborts;
    public int SendInvocations;
    public int Disposals;
    public Exception? DisposalFailure { get; set; }
    public Exception? SendFailure { get; set; }
    public Task? SendWait { get; set; }
    public System.Collections.Concurrent.ConcurrentQueue<(string RequestId, ToolResultObject Result)> ToolResults { get; } = new();
    public Task? DisposalWait { get; set; }
    public TaskCompletionSource DisposalStarted { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public TaskCompletionSource Sent { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public Task<bool> RestrictBuiltInAgentsAsync(CancellationToken token) { Operations.Add("restrict"); return Task.FromResult(restrictionSucceeds); }
    public IDisposable Subscribe(Action<SessionEvent> handler) { _handler = handler; return new MemoryCopilotSubscription(() => _handler = null); }
    public async Task SendAsync(MessageOptions message, CancellationToken token)
    {
        SendInvocations++;
        token.ThrowIfCancellationRequested(); Operations.Add("send"); Sent.TrySetResult();
        Emit(new AssistantMessageDeltaEvent { Data = new AssistantMessageDeltaData { MessageId = "message", DeltaContent = "synthetic response" } });
        if (SendFailure is { } failure) throw failure;
        if (completeOnSend) Emit(new SessionIdleEvent { Data = new SessionIdleData { Mode = SessionMode.Interactive } });
        if (SendWait is { } wait) await wait;
    }
    public void Emit(SessionEvent value) => _handler?.Invoke(value);
    public Action<SessionEvent> CaptureEventHandler() => _handler ?? throw new InvalidOperationException("No subscription is active.");
    public Task AbortAsync(CancellationToken token) { Aborts++; return Task.CompletedTask; }
    public Task SubmitToolResultAsync(string requestId, ToolResultObject result, CancellationToken token)
    {
        ToolResults.Enqueue((requestId, result));
        return Task.CompletedTask;
    }
    public async ValueTask DisposeAsync()
    {
        Disposals++;
        _handler = null;
        DisposalStarted.TrySetResult();
        if (DisposalWait is { } wait) await wait;
        if (DisposalFailure is { } failure) throw failure;
    }
}
