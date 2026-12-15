using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Application.Agents.Editing;
using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.Desktop.Agents;


/// <summary>
/// One registered proposal and the current state of its hunks. Immutable snapshot: the store replaces it on every
/// update. The proposal keeps <see cref="AgentEditProposal.OriginalText"/>, so the original is never lost.
/// </summary>
public sealed record AgentEditProposalEntry(AgentEditProposal Proposal, IReadOnlyList<AgentEditHunkState> HunkStates)
{
    public Guid Id => Proposal.Id;

    public AgentEditProposalStatus Status
    {
        get
        {
            var applied = HunkStates.Count(static state => state is AgentEditHunkState.Applied or AgentEditHunkState.Kept);
            var pending = HunkStates.Count(static state => state == AgentEditHunkState.Pending);
            var stale = HunkStates.Count(static state => state == AgentEditHunkState.Stale);
            if (HunkStates.Count == 0 || pending == HunkStates.Count)
            {
                return AgentEditProposalStatus.Registered;
            }

            if (applied == HunkStates.Count)
            {
                return AgentEditProposalStatus.Applied;
            }

            if (applied > 0)
            {
                return AgentEditProposalStatus.PartiallyApplied;
            }

            return stale > 0 && pending == 0 ? AgentEditProposalStatus.Stale
                : pending > 0 ? AgentEditProposalStatus.Registered
                : AgentEditProposalStatus.Discarded;
        }
    }

    public bool HasPending => HunkStates.Any(static state => state == AgentEditHunkState.Pending);

    public bool HasApplied => HunkStates.Any(static state => state is AgentEditHunkState.Applied or AgentEditHunkState.Kept);
}
