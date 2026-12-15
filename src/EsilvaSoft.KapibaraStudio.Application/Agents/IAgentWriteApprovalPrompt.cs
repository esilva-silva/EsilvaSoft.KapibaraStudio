using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;


/// <summary>
/// Port to the local human approval UI. The implementation shows the trusted <see cref="AgentWriteApprovalPrompt"/>
/// (destination, identity, before-state and literal change) and returns the human's choice: <c>Rejeitar</c> or
/// <c>Aprovar uma vez</c>. There is no "always approve" for writes. Escape, close, restart and cancellation answer
/// <see cref="AgentApprovalOutcome.Denied"/>; <see langword="null"/> means no trusted UI is available.
/// </summary>
public interface IAgentWriteApprovalPrompt
{
    Task<AgentApprovalOutcome?> RequestDecisionAsync(AgentWriteApprovalPrompt prompt, CancellationToken cancellationToken);
}
