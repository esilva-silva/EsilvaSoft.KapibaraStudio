using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;


public sealed record AgentMcpChannelProvisioning(
    AgentMcpChannelStatus Status,
    AgentMcpChannelHandle? Handle = null,
    McpServerLaunchSpec? LaunchSpec = null)
{
    public bool IsReady => Status == AgentMcpChannelStatus.Ready && Handle is not null && LaunchSpec is not null;
}
