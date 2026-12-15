using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Application.Agents.Broker;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Infrastructure;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class MemoryTransport : IAgentBrokerLocalTransport
{
    public AgentBrokerEndpoint GetEndpoint(Guid workspaceId) =>
        AgentBrokerEndpoint.ForWorkspace(workspaceId, new AgentBrokerEndpointIdentity(true, "synthetic-user"));
    public void PrepareServerEndpoint(AgentBrokerEndpoint endpoint) { }
    public bool HasPrivateDirectory(AgentBrokerEndpoint endpoint) => true;
    public IAgentBrokerServerInstance CreateServerInstance(AgentBrokerEndpoint endpoint, int maximumConnections, bool firstInstance) =>
        new MemoryServerInstance();
    public Task<Stream> ConnectAsync(AgentBrokerEndpoint endpoint, TimeSpan timeout, CancellationToken cancellationToken) =>
        throw new AssertionException("O transporte de cliente não deve ser usado pelo provisionador.");
    public void RemoveServerEndpoint(AgentBrokerEndpoint endpoint) { }
}
