namespace EsilvaSoft.KapibaraStudio.Core.Agents;

/// <summary>Turn terminal state. Cancellation never implies rollback of an operation already dispatched.</summary>
public enum AgentTurnOutcome
{
    Completed,
    Cancelled,
    Failed,
    OutcomeUnknown,
    TimedOut,
}
