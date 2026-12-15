using System.Reflection;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Application.Agents.Broker;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Infrastructure;
using EsilvaSoft.KapibaraStudio.Testing;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

[TestFixture, Category("Unit")]
public sealed class AgentMcpChannelExecutableProbeTests
{
    [Test]
    public async Task MissingExecutableUsesFakePathProbeAndStopsBeforeBrokerOrCredentialWork()
    {
        var probe = new FakePathProbe(fileExists: false);
        await using var provisioner = Create(probe);

        var result = await provisioner.OpenSessionAsync("claude-code", Guid.NewGuid());

        Assert.Multiple(() =>
        {
            Assert.That(result.Status, Is.EqualTo(AgentMcpChannelStatus.ServerExecutableMissing));
            Assert.That(probe.FileExistCalls, Is.EqualTo(1));
            Assert.That(probe.LastFilePath, Is.EqualTo(SyntheticPaths.Combine("synthetic-mcp-proxy")));
        });
    }

    [TestCase(false, AgentToolExposureStage.Metadata, AgentMcpChannelStatus.UnavailableOnPlatform)]
    [TestCase(true, AgentToolExposureStage.None, AgentMcpChannelStatus.ToolsNotReleased)]
    public async Task EarlierAvailabilityChecksDoNotProbeFileSystem(bool platformSupported,
        AgentToolExposureStage stage, AgentMcpChannelStatus expected)
    {
        var probe = new FakePathProbe(fileExists: true);
        await using var provisioner = Create(probe, platformSupported, stage);

        var result = await provisioner.OpenSessionAsync("claude-code", Guid.NewGuid());

        Assert.That(result.Status, Is.EqualTo(expected));
        Assert.That(probe.FileExistCalls, Is.Zero);
    }

    private static AgentMcpChannelProvisioner Create(FakePathProbe probe, bool platformSupported = true,
        AgentToolExposureStage stage = AgentToolExposureStage.Metadata) =>
        new(Proxy<IAgentToolRegistry>(), Proxy<IAgentPrincipalAuthority>(),
            Proxy<IAgentAuthorizationPolicyRepository>(), Proxy<IConnectionProfileRepository>(),
            new AgentMcpSessionRegistry(), stage, new AgentMcpChannelExecutableProbeTestFakePlatform(IsWindows: true, IsLinux: false), probe,
            serverExecutable: SyntheticPaths.Combine("synthetic-mcp-proxy"), platformSupported: platformSupported,
            brokerTransport: new AgentMcpChannelExecutableProbeTestFakeTransport());

    private static T Proxy<T>() where T : class => DispatchProxy.Create<T, AgentMcpChannelExecutableProbeTestThrowOnUseProxy>();
}
