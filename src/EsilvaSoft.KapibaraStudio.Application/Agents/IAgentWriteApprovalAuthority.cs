using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;

/// <summary>
/// Trusted approval authority for registry writes. It freezes one proposal per approval ID, obtains the human
/// verdict from the local UI port and issues a single-use ticket bound to the proposal's operation hash, principal,
/// session, turn and invocation. The ticket never passes through model output, tool arguments or client
/// permissions, so <c>approved=true</c> in any of them has no effect.
/// </summary>
public interface IAgentWriteApprovalAuthority
{
    /// <summary>
    /// Presents the frozen proposal and waits (bounded) for the human verdict. Cancellation, timeout, an absent UI or a
    /// rejection never produce a ticket.
    /// </summary>
    Task<AgentWriteApprovalGrant> RequestApprovalAsync(AgentWriteProposal proposal, CancellationToken cancellationToken);

    /// <summary>
    /// Atomically consumes the ticket for <paramref name="current"/>, a proposal rebuilt from revalidated state right
    /// before dispatch. Succeeds at most once per ticket, only before expiry and only when every binding matches.
    /// </summary>
    AgentWriteApprovalConsumption TryConsume(AgentWriteApprovalTicket? ticket, AgentWriteProposal? current);
}
