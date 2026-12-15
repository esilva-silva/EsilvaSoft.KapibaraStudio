using System.Reflection;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Application.Agents.Broker;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Infrastructure;
using EsilvaSoft.KapibaraStudio.Testing;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class AgentMcpChannelExecutableProbeTestFakeTransport : IAgentBrokerLocalTransport
{
    public AgentBrokerEndpoint GetEndpoint(Guid workspaceId) => throw new AssertionException("Não deve abrir transporte.");
    public void PrepareServerEndpoint(AgentBrokerEndpoint endpoint) => throw new AssertionException("Não deve abrir transporte.");
    public bool HasPrivateDirectory(AgentBrokerEndpoint endpoint) => throw new AssertionException("Não deve consultar diretório.");
    public IAgentBrokerServerInstance CreateServerInstance(AgentBrokerEndpoint endpoint, int maximumConnections, bool firstInstance) =>
        throw new AssertionException("Não deve abrir transporte.");
    public Task<Stream> ConnectAsync(AgentBrokerEndpoint endpoint, TimeSpan timeout, CancellationToken cancellationToken) =>
        throw new AssertionException("Não deve abrir transporte.");
    public void RemoveServerEndpoint(AgentBrokerEndpoint endpoint) => throw new AssertionException("Não deve alterar endpoint.");
}
