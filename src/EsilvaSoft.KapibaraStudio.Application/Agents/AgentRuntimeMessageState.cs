using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;

internal sealed class AgentRuntimeMessageState(AgentMessageId id)
{
    public AgentMessageId Id { get; } = id;

    public bool Open { get; set; } = true;
}
