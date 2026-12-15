using System.Collections.Concurrent;
using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;


public interface IAgentNativeChatTurnScopes
{
    bool Register(AgentNativeChatTurnScope scope);
    AgentNativeChatTurnScope? Find(Guid sessionId, Guid turnId);
    IReadOnlyList<AgentNativeChatTurnScope> Snapshot();
    bool Remove(Guid sessionId, Guid turnId);
}
