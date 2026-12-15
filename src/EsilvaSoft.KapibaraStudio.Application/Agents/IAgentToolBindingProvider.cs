using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;

/// <summary>
/// Trusted binding of an agent session to the authenticated principal and the typed output destination used by the
/// shared tool registry. Implementations derive both from authenticated composition state, never from provider output,
/// tool arguments or model text. Returning null denies the call.
/// </summary>
public interface IAgentToolBindingProvider
{
    Task<AgentToolBinding?> ResolveAsync(
        AgentSessionId sessionId,
        AgentTurnId turnId,
        string providerId,
        string toolName,
        CancellationToken cancellationToken);
}
