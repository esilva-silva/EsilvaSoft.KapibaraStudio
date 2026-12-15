namespace EsilvaSoft.KapibaraStudio.Core.Agents;

public enum AgentEventKind
{
    SessionStarted,
    MessageStarted,
    MessageDelta,
    MessageCompleted,
    ToolRequested,
    ToolStarted,
    ToolCompleted,
    ToolFailed,
    ApprovalRequested,
    ApprovalGranted,
    ApprovalDenied,
    FileChangeProposed,
    DatabaseChangeProposed,
    TaskStarted,
    TaskProgress,
    TaskCompleted,
    AgentError,
    SessionCompleted,
    UsageUpdated,
    ReasoningStarted,
    ReasoningDelta,
    ReasoningCompleted,
}
