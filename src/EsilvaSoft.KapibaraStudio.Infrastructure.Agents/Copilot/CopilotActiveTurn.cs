using System.Text.Json;
using System.Threading.Channels;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.SystemAdapters.Copilot;
using GitHub.Copilot;

namespace EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Copilot;

internal sealed class CopilotActiveTurn : IDisposable
{
    private readonly CancellationTokenSource _cancel;
    private readonly object _eventGate = new();
    private readonly Dictionary<string, (AgentMessageId Id, bool Started, bool HasDelta)> _messages = new(StringComparer.Ordinal);
    private readonly HashSet<string> _completedMessages = new(StringComparer.Ordinal);
    private readonly HashSet<string> _toolRequestIds = new(StringComparer.Ordinal);
    private readonly HashSet<Guid> _sdkEventIds = [];
    public CopilotActiveTurn(AgentTurnId turnId, CancellationToken cancellationToken)
    {
        TurnId = turnId;
        _cancel = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
    }

    public AgentTurnId TurnId { get; }
    public CancellationToken Token => _cancel.Token;
    public Channel<AgentProviderEvent> Events { get; } = Channel.CreateUnbounded<AgentProviderEvent>(
        new UnboundedChannelOptions { SingleReader = true, SingleWriter = false });
    public TaskCompletionSource Done { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public TaskCompletionSource ProductionCompleted { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public Dictionary<AgentToolCallId, string> Pending { get; } = [];
    public ICopilotRuntimeSession? Session { get; set; }
    public bool Sent { get; set; }
    public bool Cancelled { get; private set; }
    private int _terminal;
    public bool IsTerminal => Volatile.Read(ref _terminal) != 0;
    public void ProcessEvent(SessionEvent evt, HashSet<string> allowed)
    {
        lock (_eventGate)
        {
            // Serialize message state, identity acceptance and terminal transitions. A callback captured
            // by an older subscription always stays on its originating turn and cannot reopen it.
            if (_terminal != 0) return;
            // SDK 1.0.14 identifies events with a UUID. An empty ID carries no deduplication evidence.
            if (evt.Id != Guid.Empty)
            {
                if (_sdkEventIds.Contains(evt.Id)) return;
                if (_sdkEventIds.Count >= CopilotSubscriptionAgentSession.MaximumSdkEventIdsPerTurn)
                {
                    Emit(new AgentProviderEvent(AgentEventKind.AgentError, "CopilotSessionStreamFailed"));
                    Complete();
                    return;
                }
                _sdkEventIds.Add(evt.Id);
            }
            CopilotSubscriptionAgentSession.MapEvent(this, evt, allowed);
        }
    }
    public void Complete()
    {
        lock (_eventGate) Interlocked.Exchange(ref _terminal, 1);
        Done.TrySetResult();
    }
    public void Cancel()
    {
        Cancelled = true;
        _cancel.Cancel();
        Complete();
    }
    public void Dispose() => _cancel.Dispose();
    public void Emit(AgentProviderEvent item)
    {
        lock (_eventGate)
        {
            if (_terminal == 0) Events.Writer.TryWrite(item);
        }
    }

    public void StartMessage(string? key)
    {
        if (string.IsNullOrEmpty(key) || _messages.ContainsKey(key) || _completedMessages.Contains(key)) return;
        var id = AgentMessageId.New();
        _messages[key] = (id, true, false);
        Emit(new AgentProviderEvent(AgentEventKind.MessageStarted, MessageId: id));
    }

    public void Delta(string? key, string? text)
    {
        if (string.IsNullOrEmpty(key) || string.IsNullOrEmpty(text) || _completedMessages.Contains(key)) return;
        StartMessage(key);
        var message = _messages[key];
        _messages[key] = (message.Id, true, true);
        Emit(new AgentProviderEvent(AgentEventKind.MessageDelta, text, MessageId: message.Id));
    }

    public void CompleteMessage(string? key, string? content)
    {
        if (string.IsNullOrEmpty(key)) return;
        StartMessage(key);
        if (!_messages.TryGetValue(key, out var message)) return;
        if (!message.HasDelta && !string.IsNullOrEmpty(content))
            Emit(new AgentProviderEvent(AgentEventKind.MessageDelta, content, MessageId: message.Id));
        Emit(new AgentProviderEvent(AgentEventKind.MessageCompleted, MessageId: message.Id));
        _messages.Remove(key);
        _completedMessages.Add(key);
    }

    public void RequestTool(ExternalToolRequestedData data, HashSet<string> allowed)
    {
        if (IsTerminal) return;

        if (string.IsNullOrWhiteSpace(data.RequestId) || string.IsNullOrWhiteSpace(data.ToolName) ||
            !data.Arguments.HasValue || data.Arguments.Value.ValueKind is JsonValueKind.Undefined or JsonValueKind.Null)
        {
            Emit(new AgentProviderEvent(AgentEventKind.AgentError, "CopilotToolRequestInvalid"));
            Complete();
            return;
        }

        if (!allowed.Contains(data.ToolName))
        {
            Emit(new AgentProviderEvent(AgentEventKind.AgentError, "CopilotToolNotPlanned"));
            Complete();
            return;
        }

        var id = AgentToolCallId.New();
        lock (Pending)
        {
            if (Pending.Count >= 32 || !_toolRequestIds.Add(data.RequestId))
            {
                Emit(new AgentProviderEvent(AgentEventKind.AgentError, "CopilotInvalidPlan"));
                Complete();
                return;
            }

            Pending[id] = data.RequestId;
        }
        Emit(new AgentProviderEvent(AgentEventKind.ToolRequested, ToolCallId: id,
            ToolName: data.ToolName, ArgumentsJson: data.Arguments?.GetRawText() ?? "{}"));
    }

    public bool TryTakeTool(AgentToolCallId id, out string requestId)
    {
        lock (_eventGate)
        {
            // A queued result cannot reopen a turn already closed by idle/error/cancellation.
            // Serialize acceptance with terminal events, using the same lock order as RequestTool.
            if (_terminal != 0)
            {
                requestId = string.Empty;
                return false;
            }
            lock (Pending) return Pending.Remove(id, out requestId!);
        }
    }
}
