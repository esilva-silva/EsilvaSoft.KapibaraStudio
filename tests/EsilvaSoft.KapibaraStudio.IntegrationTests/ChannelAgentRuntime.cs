using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Threading.Channels;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Desktop.Agents;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests;


/// <summary>Runtime double for deterministic rendering: events are pushed by the test through a channel.</summary>
internal sealed class ChannelAgentRuntime : IAgentRuntime
{
    private Channel<AgentEvent> _events = Channel.CreateUnbounded<AgentEvent>();
    private long _sequence;

    public AgentSessionId SessionId { get; } = AgentSessionId.New();

    public AgentTurnRequest? LastRequest { get; private set; }

    public ConcurrentQueue<AgentApprovalDecision> Decisions { get; } = new();

    public int CancelCalls { get; private set; }

    public Exception? DecisionFailure { get; set; }

    /// <summary>Options of every session start, in order (e.g. the captured working directory).</summary>
    public ConcurrentQueue<AgentSessionOptions> SessionOptions { get; } = new();

    public ConcurrentQueue<AgentEvent> YieldedEvents { get; } = new();

    /// <summary>When set, session start waits for it (lets tests change UI state during the await).</summary>
    public TaskCompletionSource? SessionGate { get; set; }

    public async Task<AgentSessionId> StartSessionAsync(AgentSessionOptions options, CancellationToken cancellationToken)
    {
        SessionOptions.Enqueue(options);
        if (SessionGate is { } gate)
        {
            await gate.Task.WaitAsync(cancellationToken);
        }

        return SessionId;
    }

    public async IAsyncEnumerable<AgentEvent> RunTurnAsync(AgentSessionId sessionId, AgentTurnRequest request,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        LastRequest = request;
        var reader = _events.Reader;
        while (await reader.WaitToReadAsync(cancellationToken))
        {
            while (reader.TryRead(out var item))
            {
                YieldedEvents.Enqueue(item);
                yield return item;
                if (item.Kind == AgentEventKind.TaskCompleted && item.TurnId == request.TurnId)
                {
                    _events = Channel.CreateUnbounded<AgentEvent>();
                    yield break;
                }
            }
        }
    }

    public void Push(AgentTurnId? turn, AgentEventKind kind, string? text = null, AgentTurnOutcome? outcome = null,
        string? errorCode = null, AgentToolCallId? call = null, AgentApprovalId? approval = null, AgentMessageId? message = null,
        string? tool = null, AgentToolResultStatus? status = null, AgentSessionId? session = null, AgentToolOrigin? origin = null) =>
        _events.Writer.TryWrite(new AgentEvent(1, Guid.NewGuid(), session ?? SessionId, turn, Interlocked.Increment(ref _sequence),
            DateTimeOffset.UtcNow, Guid.NewGuid(), kind, text, outcome, errorCode, call, approval, message, tool, status)
        {
            ToolOrigin = origin,
        });

    public Task SubmitToolResultAsync(AgentToolResult result, CancellationToken cancellationToken) => Task.CompletedTask;

    public Task DecideApprovalAsync(AgentApprovalDecision decision, CancellationToken cancellationToken)
    {
        if (DecisionFailure is { } failure)
        {
            return Task.FromException(failure);
        }

        Decisions.Enqueue(decision);
        return Task.CompletedTask;
    }

    public Task CancelTurnAsync(AgentSessionId sessionId, AgentTurnId turnId, CancellationToken cancellationToken)
    {
        CancelCalls++;
        return Task.CompletedTask;
    }

    public Task CloseSessionAsync(AgentSessionId sessionId, CancellationToken cancellationToken) => Task.CompletedTask;
}
