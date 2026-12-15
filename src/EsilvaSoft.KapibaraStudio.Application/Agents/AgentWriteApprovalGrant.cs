using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;


/// <summary>Human verdict for one proposal; <see cref="Ticket"/> exists only when granted.</summary>
public sealed class AgentWriteApprovalGrant
{
    private AgentWriteApprovalGrant(AgentWriteApprovalVerdict verdict, AgentWriteApprovalTicket? ticket,
        DateTimeOffset? decidedAtUtc)
    {
        Verdict = verdict;
        Ticket = ticket;
        DecidedAtUtc = decidedAtUtc;
    }

    public AgentWriteApprovalVerdict Verdict { get; }
    public AgentWriteApprovalTicket? Ticket { get; }
    public DateTimeOffset? DecidedAtUtc { get; }

    internal static AgentWriteApprovalGrant Granted(AgentWriteApprovalTicket ticket, DateTimeOffset decidedAtUtc) =>
        new(AgentWriteApprovalVerdict.Granted, ticket ?? throw new ArgumentNullException(nameof(ticket)), decidedAtUtc);

    internal static AgentWriteApprovalGrant Denied(AgentWriteApprovalVerdict verdict) =>
        verdict == AgentWriteApprovalVerdict.Granted || !Enum.IsDefined(verdict)
            ? throw new ArgumentOutOfRangeException(nameof(verdict))
            : new(verdict, null, null);
}
