using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

/// <summary>State of one turn. Each turn owns its CTS; nothing is shared with other tabs or turns.</summary>
internal sealed class AgentChatTurnRun(AgentTurnId turnId, CancellationTokenSource cancellation)
{
    // Guards the CTS so a concurrent cancel request and the turn's own disposal never race: once disposed, a
    // cancel request is a silent no-op instead of an ObjectDisposedException.
    private readonly object _cancelGate = new();
    private Task? _cancelTask;
    private bool _disposed;

    public AgentTurnId TurnId { get; } = turnId;
    public required AgentChatConversation Conversation { get; init; }
    public Task? Completion { get; set; }

    public CancellationTokenSource Cancellation { get; } = cancellation;

    public AgentSessionId? SessionId { get; set; }

    public string? ErrorCode { get; set; }

    /// <summary>Provider of the reviewed package that started this turn (fixed for the turn).</summary>
    public string ProviderId { get; init; } = "";
    public string? LocalQuestion { get; init; }
    public string? LocalPackage { get; init; }

    public bool PersistProviderSession { get; init; } = true;

    public bool PersistReasoning { get; set; }

    public int ReasoningRetentionDays { get; set; } = 7;

    public bool HasCapturedDocumentTool { get; set; }

    public Dictionary<AgentMessageId, AgentChatMessageItem> Messages { get; } = [];

    public Dictionary<AgentToolCallId, AgentToolCallItem> Tools { get; } = [];

    public Dictionary<AgentApprovalId, AgentApprovalCardItem> Approvals { get; } = [];

    /// <summary>Active reasoning row is intentionally absent from persisted conversation entries.</summary>
    public AgentReasoningItem? Reasoning { get; set; }

    /// <summary>Requests cancellation of this turn's token. Idempotent and safe after the turn already finished
    /// and disposed its CTS: cancelling a finished turn does nothing, it never throws.</summary>
    public Task RequestCancellationAsync()
    {
        lock (_cancelGate)
        {
            return _disposed ? Task.CompletedTask : _cancelTask ??= Cancellation.CancelAsync();
        }
    }

    /// <summary>Disposes the CTS once the turn is fully finished. Mutually exclusive with
    /// <see cref="RequestCancellationAsync"/> under the same gate, so a cancel arriving exactly as the turn ends
    /// never observes a disposed token source.</summary>
    public void DisposeCancellation()
    {
        lock (_cancelGate)
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            Cancellation.Dispose();
        }
    }
}
