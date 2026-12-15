namespace EsilvaSoft.KapibaraStudio.Core.Agents;

/// <summary>
/// Trusted request shown to the local human approver. It is built by the registry from the frozen proposal and the
/// before-state read by the write source, never from model text. <paramref name="BeforeEjson"/> is the bounded
/// current target (document or index definition) and <see cref="AgentApprovalDetails.Change"/> the literal change;
/// nothing was executed to produce them. The operation hash never leaves the trusted side.
/// </summary>
public sealed record AgentWriteApprovalPrompt(
    AgentSessionId SessionId,
    AgentTurnId TurnId,
    AgentApprovalId ApprovalId,
    AgentWriteOperationKind Operation,
    AgentApprovalDetails Details,
    string? BeforeEjson);
