using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;

internal enum AgentRuntimeInteractionState
{
    Announcing,
    Pending,
    Dispatching,
    Submitting,
    Answered,
}
