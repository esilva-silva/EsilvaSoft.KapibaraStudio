using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;

/// <summary>
/// Human answer to one tool confirmation. Session grants are accepted only for read-only categories and exact canonical
/// arguments; mutation, command and network categories remain one-call approvals.
/// </summary>
public enum AgentToolConfirmationDecision
{
    Rejected = 0,
    ApprovedOnce = 1,
    ApprovedThisSession = 2,
}
