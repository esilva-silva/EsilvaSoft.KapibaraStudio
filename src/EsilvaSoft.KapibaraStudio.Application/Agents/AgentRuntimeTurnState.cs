using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;

/// <summary>
/// One turn. The CTS is owned by this turn only (never shared across sessions or tabs) and is not linked: external
/// tokens are attached through registrations that are disposed when the turn finishes.
/// </summary>
internal sealed class AgentRuntimeTurnState
{
    private readonly object _cancelGate = new();
    private CancellationTokenRegistration _consumerRegistration;
    private CancellationTokenRegistration _lifetimeRegistration;
    private Task? _cancelTask;
    private int _reason;
    private AgentRuntimeTurnFailure? _failure;

    public AgentRuntimeTurnState(AgentSessionId sessionId, AgentRuntimeSessionState session, AgentTurnRequest request, AgentRuntimeOptions options)
    {
        SessionId = sessionId;
        Session = session;
        Request = request;
        MaximumToolCalls = (session.ProviderId is AgentProviderIds.GitHubCopilotSubscription or "local") &&
            request.Plan is { IsBlocked: false } && request.Permissions is { IsWellFormed: true } permissions &&
            permissions.ProviderId == session.ProviderId
            ? permissions.MaximumToolCallsPerTurn : options.MaxToolCallsPerTurn;
        TurnId = request.TurnId;
        Token = Cts.Token;
        Queue = new AgentRuntimeEventQueue(session.NextSequence, options.MaxQueuedEvents, options.MaxQueuedBytes,
            options.MaxDeltaChars);
    }

    public AgentSessionId SessionId { get; }

    public AgentRuntimeSessionState Session { get; }

    public AgentTurnRequest Request { get; }

    public int? MaximumToolCalls { get; }

    public AgentTurnId TurnId { get; }

    public Guid CorrelationId { get; } = Guid.NewGuid();

    public CancellationTokenSource Cts { get; } = new();

    public CancellationToken Token { get; }

    public AgentRuntimeEventQueue Queue { get; }

    public object Gate { get; } = new();

    public Dictionary<string, AgentRuntimeMessageState> Messages { get; } = new(StringComparer.Ordinal);

    /// <summary>Runtime-owned open reasoning block; terminal publication closes it if provider delivery is cancelled.</summary>
    public bool ReasoningOpen { get; set; }

    public Dictionary<AgentToolCallId, AgentRuntimeToolCallState> Tools { get; } = [];

    public Dictionary<AgentApprovalId, AgentRuntimeApprovalState> Approvals { get; } = [];

    public Dictionary<string, long> UsageRevisions { get; } = new(StringComparer.Ordinal);

    /// <summary>Keyed by the adapter's call ID; guarded by <see cref="Gate"/>.</summary>
    public Dictionary<AgentToolCallId, AgentRuntimeObservedToolState> ObservedTools { get; } = [];

    /// <summary>Adapter report read after drain, only when the runtime stopped the turn itself.</summary>
    public AgentTurnCancellationReport CancellationReport { get; set; }

    public List<Task> Background { get; } = [];

    /// <summary>Set under <see cref="Gate"/> when the pump stops; no new work or delivery may start.</summary>
    public bool Finalizing { get; set; }

    /// <summary>Set under <see cref="Gate"/> with the terminal event; every later event is discarded.</summary>
    public bool Finalized { get; set; }

    public bool ToolOutcomeUnknown { get; set; }

    public TaskCompletionSource Drained { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public Task PumpTask { get; set; } = Task.CompletedTask;

    public AgentRuntimeTurnCancelReason Reason => (AgentRuntimeTurnCancelReason)Volatile.Read(ref _reason);

    public string? FailureCode => Volatile.Read(ref _failure)?.Code;
    public LocalToolCallRejection? ToolCallRejection => Volatile.Read(ref _failure)?.ToolCallRejection;

    public AgentEvent Create(
        long sequence, AgentEventKind kind, string? text = null, AgentTurnOutcome? outcome = null,
        string? errorCode = null, AgentToolCallId? toolCallId = null, AgentApprovalId? approvalId = null,
        AgentMessageId? messageId = null, string? toolName = null, AgentToolResultStatus? toolStatus = null,
        bool observed = false) =>
        new(1, Guid.NewGuid(), SessionId, TurnId, sequence, DateTimeOffset.UtcNow, CorrelationId, kind, text,
            outcome, errorCode, toolCallId, approvalId, messageId, toolName, toolStatus)
        {
            // Sanitized kind only, from the session destination (provider IsLocal); never from provider output.
            ToolDestination = toolCallId is null ? null
                : Session.OutputDestination.IsExternal ? AgentDataDestinationKind.External : AgentDataDestinationKind.Local,
            ToolOrigin = toolCallId is null ? null : observed ? AgentToolOrigin.ProviderObserved : AgentToolOrigin.Registry,
        };

    public void AttachCancellation(CancellationToken consumer, CancellationToken lifetime)
    {
        _consumerRegistration = consumer.Register(
            static state => ((AgentRuntimeTurnState)state!).RequestCancel(AgentRuntimeTurnCancelReason.Consumer), this);
        _lifetimeRegistration = lifetime.Register(
            static state => ((AgentRuntimeTurnState)state!).RequestCancel(AgentRuntimeTurnCancelReason.SessionClosed), this);
    }

    public void DetachCancellation()
    {
        _consumerRegistration.Dispose();
        _lifetimeRegistration.Dispose();
    }

    public void RequestCancel(AgentRuntimeTurnCancelReason reason)
    {
        Interlocked.CompareExchange(ref _reason, (int)reason, (int)AgentRuntimeTurnCancelReason.None);
        lock (_cancelGate)
        {
            // CancelAsync runs callbacks off the caller, so no caller lock or stream continuation runs inline.
            _cancelTask ??= Cts.CancelAsync();
        }
    }

    public void SetFailure(string code, LocalToolCallRejection? toolCallRejection = null) =>
        Interlocked.CompareExchange(ref _failure, new AgentRuntimeTurnFailure(code, toolCallRejection), null);

    public void Fail(string code, LocalToolCallRejection? toolCallRejection = null)
    {
        SetFailure(code, toolCallRejection);
        RequestCancel(AgentRuntimeTurnCancelReason.Failed);
    }

    /// <summary>Starts <paramref name="action"/> only if the turn still accepts work, and tracks it for drain.</summary>
    public Task? TryStartTracked(Func<Task> action)
    {
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var task = RunAfterAsync(gate.Task, action);
        lock (Gate)
        {
            if (Finalizing)
            {
                gate.SetCanceled();
                return null;
            }

            Background.Add(task);
        }

        gate.SetResult();
        return task;
    }

    private static async Task RunAfterAsync(Task gate, Func<Task> action)
    {
        await gate.ConfigureAwait(false);
        await action().ConfigureAwait(false);
    }
}
