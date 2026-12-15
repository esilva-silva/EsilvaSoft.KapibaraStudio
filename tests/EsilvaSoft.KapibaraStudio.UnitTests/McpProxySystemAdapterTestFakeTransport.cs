using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents.Broker;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Infrastructure;
using EsilvaSoft.KapibaraStudio.SystemAdapters;
using System.Text;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class McpProxySystemAdapterTestFakeTransport : IAgentBrokerLocalTransport
{
    public AgentBrokerEndpoint GetEndpoint(Guid workspaceId) => throw new AssertionException("Não deve consultar o SO.");
    public void PrepareServerEndpoint(AgentBrokerEndpoint endpoint) => throw new AssertionException("Não deve abrir IPC.");
    public bool HasPrivateDirectory(AgentBrokerEndpoint endpoint) => throw new AssertionException("Não deve consultar o SO.");
    public IAgentBrokerServerInstance CreateServerInstance(AgentBrokerEndpoint endpoint, int maximumConnections, bool firstInstance) =>
        throw new AssertionException("Não deve abrir IPC.");
    public Task<Stream> ConnectAsync(AgentBrokerEndpoint endpoint, TimeSpan timeout, CancellationToken cancellationToken) =>
        throw new AssertionException("Não deve abrir IPC.");
    public void RemoveServerEndpoint(AgentBrokerEndpoint endpoint) => throw new AssertionException("Não deve alterar o SO.");
}
