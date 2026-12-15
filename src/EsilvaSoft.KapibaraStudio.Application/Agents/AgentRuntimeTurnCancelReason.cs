using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;

/// <summary>First cause wins; later requests only make sure the turn token is cancelled.</summary>
internal enum AgentRuntimeTurnCancelReason
{
    None = 0,
    User,
    Consumer,
    ConsumerAbandoned,
    SessionClosed,
    ConsumerUnavailable,
    TimedOut,
    Failed,
    Finished,
}
