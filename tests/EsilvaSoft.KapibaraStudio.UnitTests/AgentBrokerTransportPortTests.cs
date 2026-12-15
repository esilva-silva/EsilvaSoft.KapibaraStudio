using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Application.Agents.Broker;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Infrastructure;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

[TestFixture]
public sealed class AgentBrokerTransportPortTests
{
    [Test]
    public void EndpointNamesAreStableAndSeparateWorkspacesAndUsers()
    {
        var workspace = Guid.NewGuid();
        var identity = new AgentBrokerEndpointIdentity(true, "S-1-5-21-first");
        var first = AgentBrokerEndpoint.ForWorkspace(workspace, identity);
        Assert.That(AgentBrokerEndpoint.ForWorkspace(workspace, identity), Is.EqualTo(first));
        Assert.That(first.PrivateDirectory, Is.Null);
        Assert.That(AgentBrokerEndpoint.ForWorkspace(Guid.NewGuid(), identity), Is.Not.EqualTo(first));
        Assert.That(AgentBrokerEndpoint.ForWorkspace(workspace, identity with { WindowsUserSid = "S-1-5-21-second" }), Is.Not.EqualTo(first));
    }

    [Test]
    public void EndpointRejectsMissingIdentityAndEmptyWorkspace()
    {
        Assert.Throws<PlatformNotSupportedException>(() => AgentBrokerEndpoint.ForWorkspace(Guid.NewGuid(), new(true)));
        Assert.Throws<PlatformNotSupportedException>(() => AgentBrokerEndpoint.ForWorkspace(Guid.NewGuid(), new(false)));
        Assert.Throws<ArgumentException>(() => AgentBrokerEndpoint.ForWorkspace(Guid.Empty, new(true, "user")));
    }

    [Test]
    public async Task StartAndStopUseFakeTransportAndDisposePendingListener()
    {
        var transport = new AgentBrokerTransportPortTestFakeTransport();
        await using var host = Host(transport);
        await host.StartAsync();
        await transport.Listener.WaitStarted.Task;
        Assert.That(host.IsRunning, Is.True);
        Assert.That(transport.Prepared, Is.EqualTo(host.Endpoint));
        Assert.That(transport.FirstInstances, Is.EqualTo(1));
        Assert.ThrowsAsync<InvalidOperationException>(() => host.StartAsync());

        await host.StopAsync();
        await host.StopAsync();

        Assert.That(host.IsRunning, Is.False);
        Assert.That(transport.Listener.DisposeCalls, Is.EqualTo(1));
        Assert.That(transport.Removed, Is.EqualTo(host.Endpoint));
        Assert.That(host.ActiveConnectionCount, Is.Zero);
    }

    [Test]
    public async Task PrivateDirectoryFailurePreventsOpeningListener()
    {
        var transport = new AgentBrokerTransportPortTestFakeTransport { PreparationFailure = new UnauthorizedAccessException("Unsafe directory.") };
        await using var host = Host(transport);

        Assert.ThrowsAsync<UnauthorizedAccessException>(() => host.StartAsync());

        Assert.That(host.IsRunning, Is.False);
        Assert.That(transport.FirstInstances, Is.Zero);
        Assert.That(transport.Removed, Is.Null);
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task EndpointCollisionFailsVisiblyAndCanBeRetried(bool unauthorized)
    {
        var transport = new AgentBrokerTransportPortTestFakeTransport
        {
            CreationFailure = unauthorized ? new UnauthorizedAccessException("Occupied") : new IOException("Occupied")
        };
        await using var host = Host(transport);
        var error = Assert.ThrowsAsync<InvalidOperationException>(() => host.StartAsync());
        Assert.That(error!.InnerException, Is.SameAs(transport.CreationFailure));
        Assert.That(host.IsRunning, Is.False);
        transport.CreationFailure = null;

        await host.StartAsync();
        await host.StopAsync();

        Assert.That(transport.FirstInstances, Is.EqualTo(2));
        Assert.That(transport.Listener.DisposeCalls, Is.EqualTo(1));
    }

    private static AgentBrokerHost Host(IAgentBrokerLocalTransport transport) =>
        new(new EmptyRegistry(), new UnusedAuthority(), new AgentBrokerOptions { WorkspaceId = Guid.NewGuid(), Enabled = true },
            transport: transport);
}
