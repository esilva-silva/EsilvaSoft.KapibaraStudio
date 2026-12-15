namespace EsilvaSoft.KapibaraStudio.Core.Agents;

/// <summary>
/// Human verdict for one frozen write proposal. Only <see cref="Granted"/> produces a single-use ticket; every other
/// value denies. <see cref="Unavailable"/> means no trusted local approval channel answered (fail closed).
/// </summary>
public enum AgentWriteApprovalVerdict
{
    Granted = 1,
    Rejected = 2,
    Expired = 3,
    Unavailable = 4,
    Cancelled = 5,
}
