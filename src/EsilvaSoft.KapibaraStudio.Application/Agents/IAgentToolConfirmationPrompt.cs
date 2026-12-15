using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;


/// <summary>
/// Implemented by the Desktop as the inline card of the originating conversation. The
/// registry applies the deadline (the runtime's <c>ApprovalTimeout</c>) and cancels the token when it expires; an
/// expired, cancelled or failed prompt is a rejection. Missing implementation means every confirmation is denied.
/// </summary>
public interface IAgentToolConfirmationPrompt
{
    Task<AgentToolConfirmationDecision> ConfirmAsync(AgentToolConfirmationRequest request, CancellationToken cancellationToken);
}
