using System.Diagnostics;
using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;

internal enum AgentEventEnqueueResult
{
    Accepted,
    Completed,
    ConsumerUnavailable,
}
