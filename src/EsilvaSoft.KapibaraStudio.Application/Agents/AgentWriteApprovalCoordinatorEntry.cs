using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;

internal sealed class AgentWriteApprovalCoordinatorEntry(AgentWriteProposal proposal, long requestedAt)
{
    public AgentWriteProposal Proposal { get; } = proposal;
    public long RequestedAt { get; } = requestedAt;
    public EntryState State { get; set; } = EntryState.Pending;
    public Guid Nonce { get; set; }
    public long GrantedAt { get; set; }
}
