using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents.Broker;

namespace EsilvaSoft.KapibaraStudio.SystemAdapters;


public static class McpProxySystemAdapters
{
    public static McpProxySystemAdapterSet Create(IHostPlatformSnapshot? platform = null,
        IAgentBrokerLocalTransport? transport = null, IClientTransportCredentialStore? credentials = null,
        IAgentMcpConsole? console = null)
    {
        platform ??= new LocalHostPlatformSnapshot();
        return new McpProxySystemAdapterSet(
            transport ?? new BrokerLocalTransport(),
            credentials ?? (platform.IsWindows
                ? new WindowsClientTransportCredentialStore()
                : platform.IsLinux ? new LinuxClientTransportCredentialStore()
                : new UnavailableClientTransportCredentialStore()),
            console ?? new LocalAgentMcpConsole());
    }
}
