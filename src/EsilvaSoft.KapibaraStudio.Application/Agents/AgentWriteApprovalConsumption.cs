using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;


/// <summary>Outcome of a consumption attempt. Only <see cref="Consumed"/> authorizes one dispatch.</summary>
public enum AgentWriteApprovalConsumption
{
    Consumed = 1,
    Unknown = 2,
    AlreadyConsumed = 3,
    Expired = 4,
    OperationMismatch = 5,
    PrincipalMismatch = 6,
    InvocationMismatch = 7,
}
