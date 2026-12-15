namespace EsilvaSoft.KapibaraStudio.Core;

public enum AgentAuditDecisionReason
{
    LegacyUnknown = 0, PolicyAllowed = 1, PolicyMissing = 2, PermissionMissing = 3,
    ApprovalRequired = 4, ApprovalGranted = 5, ApprovalRejected = 6,
    ValidationRejected = 7, LimitExceeded = 8, Cancelled = 9, ExecutionFailed = 10,
    OutcomeUncertain = 11, NotEvaluated = 12, ApprovalExpired = 13, AuditRecovery = 14,
    PolicyRevisionMismatch = 15, PolicyUnavailable = 16
}
