using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;

/// <summary>
/// One registry write dispatched by the runtime. Its deadline is re-armed around the human wait: before approval the
/// call has only the tool budget for intent and preflight when the approval bridge is composed (the combined budget,
/// execution + approval, without it), during approval only the approval window plus two stop margins, and after the
/// decision a fresh execution budget; the whole call stays within <see cref="AgentRuntimeOptions.MaxToolCallDuration"/>.
/// Every phase is finite; cancelling the turn cancels the deadline and therefore the pending approval.
/// </summary>
internal sealed class AgentRuntimeWriteCallState(AgentRuntimeTurnState turn, AgentToolCallId callId, CancellationTokenSource deadline)
{
    private readonly object _gate = new();
    private bool _released;
    private AgentRuntimeWriteApprovalPhase _phase;

    public AgentRuntimeTurnState Turn { get; } = turn;

    public AgentToolCallId CallId { get; } = callId;

    public AgentRuntimeWriteApprovalPhase Phase
    {
        get
        {
            lock (_gate)
            {
                return _phase;
            }
        }
    }

    /// <summary>Only one approval per write call; false when the call already finished or asked before.</summary>
    public bool TryBeginApproval(TimeSpan approvalBudget)
    {
        lock (_gate)
        {
            if (_released || _phase != AgentRuntimeWriteApprovalPhase.None)
            {
                return false;
            }

            _phase = AgentRuntimeWriteApprovalPhase.Pending;
            deadline.CancelAfter(approvalBudget);
            return true;
        }
    }

    public void EndApproval(bool granted, TimeSpan executionBudget)
    {
        lock (_gate)
        {
            if (_phase != AgentRuntimeWriteApprovalPhase.Pending)
            {
                return;
            }

            _phase = granted ? AgentRuntimeWriteApprovalPhase.Granted : AgentRuntimeWriteApprovalPhase.Denied;
            if (!_released)
            {
                // Execution time only starts after the human decision.
                deadline.CancelAfter(executionBudget);
            }
        }
    }

    /// <summary>Called before the deadline is disposed; later bridge calls no longer touch it.</summary>
    public void Release()
    {
        lock (_gate)
        {
            _released = true;
        }
    }
}
