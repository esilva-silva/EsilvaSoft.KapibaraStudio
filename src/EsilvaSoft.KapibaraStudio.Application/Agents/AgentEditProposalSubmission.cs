using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;


public sealed record AgentEditProposalSubmission(AgentEditProposalSubmissionStatus Status, string? ErrorCode = null)
{
    public bool Registered => Status == AgentEditProposalSubmissionStatus.Registered;
}
