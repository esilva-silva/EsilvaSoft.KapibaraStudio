using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Application.Agents.Broker;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Infrastructure;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

[TestFixture, Category("Unit")]
public sealed class AgentMcpChannelProvisionerLifecycleTests
{
    internal static readonly Guid ChannelId = Guid.Parse("10000000-0000-0000-0000-000000000001");
    internal static readonly Guid PrincipalId = Guid.Parse("20000000-0000-0000-0000-000000000002");

    [Test]
    public async Task InitialPolicyPersistenceFailureRevokesEnrolledChannelAndDoesNotRegisterScope()
    {
        var authority = new AgentMcpChannelProvisionerLifecycleTestMemoryAuthority();
        var policies = new MemoryPolicies { FailNextSave = true };
        var sessions = new AgentMcpSessionRegistry();
        await using var provisioner = Create(authority, policies, sessions, new MemoryTransport());

        var result = await provisioner.OpenSessionAsync("claude-code", Guid.NewGuid());

        Assert.Multiple(() =>
        {
            Assert.That(result.Status, Is.EqualTo(AgentMcpChannelStatus.PolicyUnavailable));
            Assert.That(authority.RevokedChannelIds, Does.Contain(ChannelId));
            Assert.That(provisioner.PendingRevocationCount, Is.Zero);
            Assert.That(sessions.FindByChannel(ChannelId), Is.Null);
            Assert.That(sessions.Count, Is.Zero);
        });
    }

    [Test]
    public async Task FailedRevocationLeavesClosedTombstoneAndNextOperationRetriesRemoval()
    {
        var authority = new AgentMcpChannelProvisionerLifecycleTestMemoryAuthority();
        var policies = new MemoryPolicies();
        var sessions = new AgentMcpSessionRegistry();
        await using var provisioner = Create(authority, policies, sessions, new MemoryTransport());
        var opened = await provisioner.OpenSessionAsync("claude-code", Guid.NewGuid());
        Assert.That(opened.IsReady, Is.True);
        authority.FailRevocation = true;

        await provisioner.CloseSessionAsync(opened.Handle!);

        var tombstone = sessions.FindByChannel(ChannelId);
        Assert.Multiple(() =>
        {
            Assert.That(provisioner.PendingRevocationCount, Is.EqualTo(1));
            Assert.That(tombstone, Is.Not.Null);
            Assert.That(tombstone!.Closed, Is.True);
            Assert.That(tombstone.Exposes("any_tool"), Is.False);
            Assert.That(tombstone.AllowsConnection(Guid.NewGuid()), Is.False);
            Assert.That(policies.SavedGrants.Last(), Is.Empty);
        });

        authority.FailRevocation = false;
        var retried = await provisioner.OpenSessionAsync("claude-code", Guid.NewGuid());
        Assert.Multiple(() =>
        {
            Assert.That(retried.IsReady, Is.True);
            Assert.That(provisioner.PendingRevocationCount, Is.Zero);
            Assert.That(sessions.FindByChannel(ChannelId), Is.Null);
            Assert.That(authority.RevokedChannelIds.Count(id => id == ChannelId), Is.GreaterThanOrEqualTo(2));
        });
    }

    [Test]
    public async Task LinuxCompositionDefaultsToUnavailableAndDoesNotEnrollAChannel()
    {
        var authority = new AgentMcpChannelProvisionerLifecycleTestMemoryAuthority();
        var provisioner = Create(authority, new MemoryPolicies(), new AgentMcpSessionRegistry(), new MemoryTransport(),
            platform: new TestPlatform(isWindows: false, isLinux: true), platformSupported: null);
        await using (provisioner)
        {
            var result = await provisioner.OpenSessionAsync("claude-code", Guid.NewGuid());

            Assert.Multiple(() =>
            {
                Assert.That(provisioner.ProductToolsAvailable, Is.False);
                Assert.That(result.Status, Is.EqualTo(AgentMcpChannelStatus.UnavailableOnPlatform));
                Assert.That(authority.EnrollmentCount, Is.Zero);
                Assert.That(provisioner.Broker, Is.Null);
            });
        }
    }

    private static AgentMcpChannelProvisioner Create(AgentMcpChannelProvisionerLifecycleTestMemoryAuthority authority, MemoryPolicies policies,
        AgentMcpSessionRegistry sessions, MemoryTransport transport, IHostPlatformSnapshot? platform = null,
        bool? platformSupported = true) =>
        new(new EmptyToolRegistry(), authority, policies, new AgentMcpChannelProvisionerLifecycleTestEmptyProfiles(), sessions,
            AgentToolExposureStage.Metadata, platform ?? new TestPlatform(), new ExistingPathProbe(),
            serverExecutable: SyntheticPaths.Combine("synthetic-mcp-server"), platformSupported: platformSupported,
            brokerTransport: transport);
}
