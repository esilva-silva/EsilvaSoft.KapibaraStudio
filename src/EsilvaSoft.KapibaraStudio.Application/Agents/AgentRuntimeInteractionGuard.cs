using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;

/// <summary>Confere a origem das respostas e a autoridade de quem solicita ou confirma uma interação.</summary>
internal sealed class AgentRuntimeInteractionGuard(
    IReadOnlyDictionary<AgentSessionId, AgentRuntimeSessionState> sessions,
    IAgentInteractionAuthority? interactionAuthority)
{
    internal AgentRuntimeSessionState? TryFindSession(AgentSessionId id) =>
        sessions.TryGetValue(id, out var session) ? session : null;

    internal AgentRuntimeSessionState FindSession(AgentSessionId id) =>
        TryFindSession(id) ?? throw new AgentRuntimeException("UnknownSession", "Session is unavailable.");

    internal static void ValidateSessionId(AgentSessionId id)
    {
        if (!id.IsValid)
        {
            throw new AgentRuntimeException("InvalidSessionId", "Session ID is invalid.");
        }
    }

    internal static AgentRuntimeTurnState FindActiveTurn(AgentRuntimeSessionState session, AgentTurnId turnId, string code, string message)
    {
        lock (session.Gate)
        {
            if (session.Closed || session.ActiveTurn is not { } turn || turn.TurnId != turnId)
            {
                throw new AgentRuntimeException(code, message);
            }

            return turn;
        }
    }

    internal async Task<bool> ValidateWithAuthorityAsync(Func<IAgentInteractionAuthority, Task<bool>> validate)
    {
        if (interactionAuthority is null)
        {
            return false;
        }

        try
        {
            return await validate(interactionAuthority).ConfigureAwait(false);
        }
        catch (Exception)
        {
            return false;
        }
    }
}
