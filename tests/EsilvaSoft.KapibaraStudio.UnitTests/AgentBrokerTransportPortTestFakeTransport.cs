using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Application.Agents.Broker;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Infrastructure;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class AgentBrokerTransportPortTestFakeTransport : IAgentBrokerLocalTransport
{
    public Exception? PreparationFailure { get; init; }
    public Exception? CreationFailure { get; set; }
    public AgentBrokerEndpoint? Prepared { get; private set; }
    public AgentBrokerEndpoint? Removed { get; private set; }
    public int FirstInstances { get; private set; }
    public FakeListener Listener { get; } = new();
    public AgentBrokerEndpoint GetEndpoint(Guid workspaceId) => AgentBrokerEndpoint.ForWorkspace(workspaceId, new(true, "fake-user"));
    public bool HasPrivateDirectory(AgentBrokerEndpoint endpoint) => true;
    public void PrepareServerEndpoint(AgentBrokerEndpoint endpoint)
    {
        if (PreparationFailure is { } error) throw error;
        Prepared = endpoint;
    }
    public IAgentBrokerServerInstance CreateServerInstance(AgentBrokerEndpoint endpoint, int maximumConnections, bool firstInstance)
    {
        Assert.That(firstInstance, Is.True, "This fixture never accepts a connection.");
        FirstInstances++;
        if (CreationFailure is { } error) throw error;
        return Listener;
    }
    public Task<Stream> ConnectAsync(AgentBrokerEndpoint endpoint, TimeSpan timeout, CancellationToken cancellationToken) =>
        throw new InvalidOperationException("The host must never act as a client through the consumer port.");
    public void RemoveServerEndpoint(AgentBrokerEndpoint endpoint) => Removed = endpoint;
}
