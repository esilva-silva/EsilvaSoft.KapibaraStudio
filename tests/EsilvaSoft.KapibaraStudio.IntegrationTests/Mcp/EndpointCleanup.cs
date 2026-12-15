using System.Text.Json;
using System.Text.Json.Nodes;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Application.Agents.Broker;
using EsilvaSoft.KapibaraStudio.Infrastructure;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests.Mcp;

internal sealed class EndpointCleanup(IAgentBrokerLocalTransport transport, AgentBrokerEndpoint endpoint) : IAsyncDisposable
{
    public ValueTask DisposeAsync()
    {
        transport.RemoveServerEndpoint(endpoint);
        return ValueTask.CompletedTask;
    }
}
