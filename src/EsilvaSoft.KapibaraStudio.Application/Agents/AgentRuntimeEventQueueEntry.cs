using System.Diagnostics;
using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;

internal sealed class AgentRuntimeEventQueueEntry(AgentEvent item, long bytes)
{
    public AgentEvent Event { get; set; } = item;

    public long Bytes { get; set; } = bytes;
}
