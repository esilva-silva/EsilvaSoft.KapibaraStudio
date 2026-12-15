using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Infrastructure;
using EsilvaSoft.KapibaraStudio.Infrastructure.LocalAi;
using Microsoft.Extensions.DependencyInjection;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests.Mcp;

/// <summary>Real composition root plus a credential-free external test provider and in-memory OS vault.</summary>
internal sealed class AgentPlatformCompositionTestPlatformComposition : IAsyncDisposable
{
    private readonly McpTemporaryWorkspace _workspace;
    private readonly List<Guid> _channels = [];

    private AgentPlatformCompositionTestPlatformComposition(McpTemporaryWorkspace workspace, ServiceProvider services,
        InMemoryProfileSecretStore secrets, AgentPlatformCompositionTestToolCallingProvider provider, AgentBrokerOptions? brokerOptions, ConnectionProfile profile)
    {
        _workspace = workspace;
        Services = services;
        Secrets = secrets;
        Provider = provider;
        BrokerOptions = brokerOptions;
        Profile = profile;
    }

    public ServiceProvider Services { get; }
    public InMemoryProfileSecretStore Secrets { get; }
    public AgentPlatformCompositionTestToolCallingProvider Provider { get; }
    public AgentBrokerOptions? BrokerOptions { get; }
    public ConnectionProfile Profile { get; }
    public AgentRuntimeHost RuntimeHost => Services.GetRequiredService<AgentRuntimeHost>();
    public IAgentRuntime Runtime => Services.GetRequiredService<IAgentRuntime>();
    public IAgentPrincipalAuthority Principals => Services.GetRequiredService<IAgentPrincipalAuthority>();
    public IAgentAuthorizationPolicyRepository Policies => Services.GetRequiredService<IAgentAuthorizationPolicyRepository>();

    public static async Task<AgentPlatformCompositionTestPlatformComposition> CreateAsync(AgentToolExposureStage stage, bool withBroker)
    {
        var workspace = new McpTemporaryWorkspace();
        var secrets = new InMemoryProfileSecretStore();
        var provider = new AgentPlatformCompositionTestToolCallingProvider(AgentPlatformCompositionTests.ExternalProviderId);
        var collection = new ServiceCollection();
        collection.AddKapibaraStudioInfrastructure(workspace.DatabasePath, new AgentPlatformOptions { ToolExposureStage = stage });
        collection.AddKapibaraStudioLocalAiInfrastructure();
        collection.AddSingleton<ISecretStore>(secrets);
        collection.AddSingleton<IAgentProvider>(provider);
        AgentBrokerOptions? brokerOptions = null;
        if (withBroker)
        {
            brokerOptions = new AgentBrokerOptions
            {
                WorkspaceId = Guid.NewGuid(), Enabled = true, Stage = stage, HandshakeTimeout = TimeSpan.FromSeconds(2)
            };
            collection.AddKapibaraStudioAgentBroker(brokerOptions);
        }

        var services = collection.BuildServiceProvider();
        var profiles = services.GetRequiredService<IConnectionProfileRepository>();
        await profiles.SaveAsync(ConnectionProfile.Create("Produção interna", "mongodb://db.internal:27017"));
        var profile = (await profiles.GetAllAsync()).Single();
        Assert.That(profile.SourceGenerationId, Is.Not.Null, "O owner atribui a geração da origem.");
        return new AgentPlatformCompositionTestPlatformComposition(workspace, services, secrets, provider, brokerOptions, profile);
    }

    public AgentPermissionGrant MetadataGrant(Guid principalId, Guid sessionId, AgentOutputDestination destination) =>
        new(principalId, AgentInvocationScope.ForSession(sessionId), Profile.SourceGenerationId!.Value,
            AgentPermission.ReadMetadata, AgentNamespaceScope.ForConnection(Profile.Id), destination, AgentOutputDataScope.Metadata);

    public async Task<McpBrokerFixtureChannel> EnrollAsync()
    {
        var enrolled = await Principals.EnrollExternalChannelAsync();
        Assert.That(enrolled.Status, Is.EqualTo(AgentChannelEnrollmentStatus.Enrolled));
        _channels.Add(enrolled.ChannelId!.Value);
        return new McpBrokerFixtureChannel(enrolled.ChannelId.Value, enrolled.PrincipalId!.Value, enrolled.ProofReference!);
    }

    public async Task<string> ProofAsync(McpBrokerFixtureChannel channel) =>
        (await Secrets.GetAsync(channel.ProofReference)).Value!;

    public async Task<List<AgentEvent>> RunTurnAsync(AgentSessionId session)
    {
        var events = new List<AgentEvent>();
        using var timeout = new CancellationTokenSource(AgentPlatformCompositionTests.Wait);
        await foreach (var item in Runtime.RunTurnAsync(session, new AgentTurnRequest(AgentTurnId.New(), "listar", "tab-a", 1),
                           timeout.Token))
        {
            events.Add(item);
        }

        return events;
    }

    public async Task<AgentToolResult> CallToolAsync(AgentSessionId session)
    {
        var before = Provider.Results.Count;
        var events = await RunTurnAsync(session);
        Assert.That(events.Last().Outcome, Is.EqualTo(AgentTurnOutcome.Completed));
        Assert.That(Provider.Results, Has.Count.EqualTo(before + 1), "Um resultado entregue ao provider por turno.");
        return Provider.Results.Last();
    }

    public async ValueTask DisposeAsync()
    {
        foreach (var channel in _channels)
        {
            await Principals.RevokeExternalChannelAsync(channel);
        }

        await Services.DisposeAsync();
        _workspace.Dispose();
    }
}
