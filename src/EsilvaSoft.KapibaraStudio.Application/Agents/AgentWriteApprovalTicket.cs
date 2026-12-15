using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;


/// <summary>
/// Opaque single-use capability returned by the approval authority on <see cref="AgentWriteApprovalVerdict.Granted"/>.
/// It has no public constructor and carries a random nonce, so it cannot be forged from a known approval ID.
/// </summary>
public sealed class AgentWriteApprovalTicket
{
    internal AgentWriteApprovalTicket(Guid approvalId, Guid nonce)
    {
        ApprovalId = approvalId;
        Nonce = nonce;
    }

    public Guid ApprovalId { get; }
    internal Guid Nonce { get; }
}
