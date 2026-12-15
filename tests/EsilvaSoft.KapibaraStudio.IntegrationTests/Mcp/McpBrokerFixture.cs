using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Application.Agents.Broker;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Infrastructure;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests.Mcp;

/// <summary>
/// Real stack behind the broker: single LiteDB owner (channels, policies, audit), real registry with the MCP
/// exposure stage and a real <see cref="AgentBrokerHost"/> on a random workspace endpoint. By default only MongoDB is
/// replaced by a deterministic index source, and profiles by an in-memory list that carries a URI canary; the
/// <c>MongoReal</c> tests pass the production sources and a profile pointing at an ephemeral <c>mongod</c>.
/// </summary>
internal sealed class McpBrokerFixture : IAsyncDisposable
{
    public const string UriCanary = "CANARY-URI-PASSWORD-7f3c1a";
    public const string Database = "app";
    public const string Collection = "items";

    /// <summary>UUID subtype 4 and an Int64 above 2^53: both must reach the MCP client byte-for-byte.</summary>
    public const string DocumentEjson =
        "{\"_id\":{\"$binary\":{\"base64\":\"ABEiM0RVZneImaq7zN3u/w==\",\"subType\":\"04\"}},\"big\":{\"$numberLong\":\"9007199254740993\"}}";

    private readonly McpTemporaryWorkspace _workspace = new();
    private readonly List<McpBrokerFixtureChannel> _channels = [];

    public McpBrokerFixture(ISecretStore secrets, AgentBrokerOptions? options = null, ConnectionProfile? profile = null,
        IMongoMetadataSource? metadata = null, IAgentMongoIndexSource? indexes = null)
    {
        Secrets = secrets;
        Owner = new LiteDbConnectionProfileRepository(_workspace.DatabasePath, secrets);
        Profile = profile ?? ConnectionProfile.Create("Produção interna", $"mongodb://svc:{UriCanary}@db.internal:27017") with
        {
            SourceGenerationId = Guid.NewGuid()
        };
        Profiles = new McpBrokerFixtureFixedProfiles(Profile);
        // Explicit test composition: the product default stage is None (see AgentBrokerOptions).
        Options = options ?? new AgentBrokerOptions
        {
            WorkspaceId = Guid.NewGuid(), Enabled = true, Stage = AgentToolExposureStage.LiteralQueries,
            HandshakeTimeout = TimeSpan.FromSeconds(2)
        };
        Registry = new AgentToolRegistry(Profiles, Owner, new AgentPermissionEvaluator(Owner), Owner,
            Options.ToolExecutionTimeout, metadata: metadata ?? new UnusedMetadata(), indexes: indexes ?? Indexes,
            exposure: AgentToolExposure.Through(Options.Stage), principalAuthority: Authority);
        Host = new AgentBrokerHost(Registry, Authority, Options, transport: new BrokerLocalTransport());
    }

    public ISecretStore Secrets { get; }
    public string WorkspaceDatabasePath => _workspace.DatabasePath;
    public LiteDbConnectionProfileRepository Owner { get; }
    public McpBrokerFixtureCountingAuthority Authority => _authority ??= new McpBrokerFixtureCountingAuthority(Owner);
    private McpBrokerFixtureCountingAuthority? _authority;
    public ConnectionProfile Profile { get; }
    public McpBrokerFixtureFixedProfiles Profiles { get; }
    public McpBrokerFixtureBlockingIndexes Indexes { get; } = new();
    public AgentBrokerOptions Options { get; }
    public AgentToolRegistry Registry { get; }
    public AgentBrokerHost Host { get; }
    public Guid WorkspaceId => Options.WorkspaceId;

    public async Task<McpBrokerFixtureChannel> EnrollAsync(bool withPolicy = true, bool grant = true)
    {
        var enrolled = await ((IAgentPrincipalAuthority)Owner).EnrollExternalChannelAsync();
        Assert.That(enrolled.Status, Is.EqualTo(AgentChannelEnrollmentStatus.Enrolled), "Cadastro do canal falhou.");
        var channel = new McpBrokerFixtureChannel(enrolled.ChannelId!.Value, enrolled.PrincipalId!.Value, enrolled.ProofReference!);
        _channels.Add(channel);
        if (withPolicy)
            await ((IAgentAuthorizationPolicyRepository)Owner).SaveAsync(channel.PrincipalId,
                grant ? Grants(channel) : [], 0);
        return channel;
    }

    public async Task<string> ProofAsync(McpBrokerFixtureChannel channel)
    {
        var proof = await Secrets.GetAsync(channel.ProofReference);
        Assert.That(proof.IsSuccess, Is.True, "Prova ausente no cofre.");
        return proof.Value!;
    }

    public AgentPermissionGrant[] Grants(McpBrokerFixtureChannel channel)
    {
        var destination = AgentOutputDestination.McpExternal(AgentBrokerProtocol.McpProviderId);
        var session = AgentInvocationScope.ForSession(channel.ChannelId);
        var generation = Profile.SourceGenerationId!.Value;
        return
        [
            new AgentPermissionGrant(channel.PrincipalId, session, generation, AgentPermission.ReadMetadata,
                AgentNamespaceScope.ForConnection(Profile.Id), destination, AgentOutputDataScope.Metadata)
        ];
    }

    public string IndexArguments(string filter = "{}") => filter == "{}"
        ? System.Text.Json.JsonSerializer.Serialize(new { connectionId = Profile.Id, database = Database, collection = Collection })
        : System.Text.Json.JsonSerializer.Serialize(new { connectionId = Profile.Id, database = Database, collection = Collection, filterEjson = filter });

    public async ValueTask DisposeAsync()
    {
        List<Exception> cleanupErrors = [];
        var cleanupPendingObserved = false;
        try { await Host.DisposeAsync(); }
        catch (Exception error) { cleanupErrors.Add(error); }

        // Revocation removes each synthetic proof from the store (the real OS vault in STDIO tests).
        foreach (var channel in _channels)
        {
            try
            {
                var status = await ((IAgentPrincipalAuthority)Owner).RevokeExternalChannelAsync(channel.ChannelId);
                if (status == AgentChannelRevocationStatus.RevokedCleanupPending)
                    cleanupPendingObserved = true;
                else if (status == AgentChannelRevocationStatus.UnknownChannel)
                    cleanupErrors.Add(new InvalidOperationException(
                        $"O canal MCP {channel.ChannelId} desapareceu antes da limpeza da fixture."));
            }
            catch (Exception error) { cleanupErrors.Add(error); }
        }

        // Retry durable pending removals once before deciding whether the workspace can be discarded.
        try
        {
            var remaining = await ((IAgentPrincipalAuthority)Owner).RecoverPendingChannelsAsync();
            if (remaining > 0)
                cleanupErrors.Add(new InvalidOperationException(
                    $"{remaining} prova(s) sintética(s) MCP continuam pendentes de remoção do cofre."));
            else if (cleanupPendingObserved)
                TestContext.Progress.WriteLine("A limpeza pendente das provas MCP foi concluída na tentativa de recuperação.");
        }
        catch (Exception error) { cleanupErrors.Add(error); }

        try { Owner.Dispose(); }
        catch (Exception error) { cleanupErrors.Add(error); }

        if (cleanupErrors.Count == 0)
        {
            _workspace.Dispose();
            return;
        }

        // Keep the durable pending marker so recovery can be retried instead of silently deleting it.
        throw new AggregateException(
            $"Falha na limpeza da fixture MCP; o workspace foi preservado em {_workspace.DatabasePath}.",
            cleanupErrors);
    }
}
