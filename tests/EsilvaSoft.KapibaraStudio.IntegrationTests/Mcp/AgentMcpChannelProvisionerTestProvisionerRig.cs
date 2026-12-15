using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Application.Agents.Broker;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Infrastructure;
using EsilvaSoft.KapibaraStudio.SystemAdapters;
using Microsoft.Extensions.DependencyInjection;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests.Mcp;

internal sealed class AgentMcpChannelProvisionerTestProvisionerRig : IAsyncDisposable
{
    public const string UriCanary = "CANARY-PROVISIONER-URI-51c2";
    private readonly McpTemporaryWorkspace _workspace = new();
    private readonly SyntheticDirectory _files = new();
    private readonly List<AgentMcpChannelProvisioner> _created = [];

    public AgentMcpChannelProvisionerTestProvisionerRig(bool exposeWorkspaceContext = false)
    {
        Folder = _files.Path;
        Executable = Path.Combine(Folder, "EsilvaSoft.KapibaraStudio.McpServer.exe");
        File.WriteAllText(Executable, "fake");
        Owner = new LiteDbConnectionProfileRepository(_workspace.DatabasePath, Secrets);
        Allowed = ConnectionProfile.Create("Permitida", $"mongodb://u:{UriCanary}@db:27017") with { SourceGenerationId = Guid.NewGuid() };
        Denied = ConnectionProfile.Create("Negada", "mongodb://localhost:27017") with { SourceGenerationId = Guid.NewGuid() };
        Profiles = new McpBrokerFixtureFixedProfiles(Allowed, Denied);
        Registry = new AgentToolRegistry(Profiles, Owner, new AgentPermissionEvaluator(Owner), Owner,
            exposure: AgentToolExposure.Through(AgentToolExposureStage.Metadata), principalAuthority: Owner,
            indexes: new AgentSessionIndexesFake(),
            metadata: new AgentSessionMetadataProbeFake(),
            sessionTools: new AgentSessionToolPorts(Sessions)
            {
                PathProbe = new LocalAgentWorkspacePathProbe(),
                WorkspaceContext = exposeWorkspaceContext ? new SyntheticWorkspaceContextSource() : null
            });
    }

    public string Folder { get; }
    public string Executable { get; }
    public InMemoryProfileSecretStore Secrets { get; } = new();
    public LiteDbConnectionProfileRepository Owner { get; }
    public ConnectionProfile Allowed { get; }
    public ConnectionProfile Denied { get; }
    public McpBrokerFixtureFixedProfiles Profiles { get; }
    public AgentMcpSessionRegistry Sessions { get; } = new();
    public AgentToolRegistry Registry { get; }

    public AgentMcpChannelProvisioner Create(bool platformSupported = true,
        AgentToolExposureStage stage = AgentToolExposureStage.Metadata, string? serverExecutable = null)
    {
        var provisioner = new AgentMcpChannelProvisioner(Registry, Owner, Owner, Profiles, Sessions, stage,
            hostPlatform: new LocalHostPlatformSnapshot(), executablePathProbe: new LocalAgentWorkspacePathProbe(),
            serverExecutable: serverExecutable ?? Executable, platformSupported: platformSupported,
            brokerTransport: new BrokerLocalTransport());
        _created.Add(provisioner);
        return provisioner;
    }

    public async ValueTask DisposeAsync()
    {
        foreach (var provisioner in _created) await provisioner.DisposeAsync();
        Owner.Dispose();
        _workspace.Dispose();
        _files.Dispose();
    }
}
