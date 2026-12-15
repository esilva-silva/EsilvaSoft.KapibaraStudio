using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Text.Json.Nodes;
using System.Threading.Channels;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Application.Agents.Broker;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Infrastructure;
using EsilvaSoft.KapibaraStudio.Infrastructure.LocalAi;
using Microsoft.Extensions.DependencyInjection;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests.Mcp;

/// <summary>
/// P7-L02/05: the agent platform is composed once, unconditionally and closed by default, over the single LiteDB owner.
/// The native runtime and the opt-in MCP broker resolve the same <see cref="IAgentToolRegistry"/> (AC-14), and the IDE
/// composes without providers, credentials or MCP (AC-15). Only MongoDB is absent: list_connections reads profiles.
/// </summary>
[TestFixture]
[NonParallelizable]
[Category("Integration")]
public sealed class AgentPlatformCompositionTests
{
    private static readonly string[] DefaultMetadataTools =
        ["list_connections", "list_databases", "list_collections", "get_indexes"];

    internal const string ExternalProviderId = "fixture";
    internal static readonly TimeSpan Wait = TimeSpan.FromSeconds(10);

    [Test]
    public void DefaultCompositionIsClosedAndNeedsNoProviderCredentialOrMcp()
    {
        using var workspace = new McpTemporaryWorkspace();
        var services = new ServiceCollection();
        services.AddKapibaraStudioInfrastructure(workspace.DatabasePath);
        services.AddKapibaraStudioLocalAiInfrastructure();
        services.AddSingleton<ISecretStore>(new InMemoryProfileSecretStore());

        Assert.Multiple(() =>
        {
            Assert.That(services.Count(item => item.ServiceType == typeof(IAgentToolRegistry)), Is.EqualTo(1));
            Assert.That(services.Count(item => item.ServiceType == typeof(IAgentRuntime)), Is.EqualTo(1));
            Assert.That(services.Any(item => item.ServiceType == typeof(AgentBrokerHost)), Is.False, "MCP continua opt-in.");
        });

        using var provider = services.BuildServiceProvider();
        var registry = provider.GetRequiredService<IAgentToolRegistry>();
        var runtime = provider.GetRequiredService<IAgentRuntime>();
        var host = provider.GetRequiredService<AgentRuntimeHost>();
        var catalog = provider.GetRequiredService<AgentProviderCatalog>();
        var authority = provider.GetRequiredService<IAgentInteractionAuthority>();

        Assert.Multiple(() =>
        {
            Assert.That(registry, Is.InstanceOf<AgentToolRegistry>());
            // ADR-056: default stage Metadata. Releasing it authorizes nothing: every call still needs a grant.
            Assert.That(((AgentToolRegistry)registry).ExposureStage, Is.EqualTo(AgentToolExposureStage.Metadata));
            Assert.That(registry.GetDescriptors(), Is.Empty, "Providers in-process não recebem grant implícito.");
            Assert.That(registry.GetChannelDescriptors().Select(descriptor => descriptor.Name), Is.SupersetOf(
                DefaultMetadataTools), "O canal autenticado pode anunciar as tools de metadados liberadas.");
            var claudeSessionTools = registry.GetSessionChannelDescriptors(AgentProviderIds.ClaudeCodeSubscription)
                .Select(descriptor => descriptor.Name).ToArray();
            Assert.That(claudeSessionTools, Does.Not.Contain(AgentToolRegistry.GetQueryResultsToolName),
                "Captured outputs require Desktop workspace ports; infrastructure alone cannot expose them.");
            Assert.That(registry.GetSessionChannelDescriptors(ExternalProviderId).Select(descriptor => descriptor.Name),
                Does.Not.Contain(AgentToolRegistry.GetQueryResultsToolName),
                "Outro provider segue limitado ao estágio global.");
            Assert.That(registry.GetSessionChannelInputSchemaJson(AgentProviderIds.ClaudeCodeSubscription,
                AgentToolRegistry.GetQueryResultsToolName), Is.Null);
            Assert.That(registry.FindDescriptor(AgentToolRegistry.GetQueryResultsToolName), Is.Null);
            Assert.That(registry.FindInProcessDescriptor(AgentProviderIds.GitHubCopilotSubscription,
                AgentToolRegistry.GetQueryResultsToolName), Is.Null,
                "Captured outputs require Desktop workspace ports.");
            Assert.That(AgentProductToolNames.ReadTools.Where(AgentProductToolNames.IsCopilotDocumentRead)
                .All(name => registry.FindInProcessDescriptor(AgentProviderIds.GitHubCopilotSubscription, name) is null),
                Is.True, "Infrastructure exposes no direct query; captured outputs wait for the Desktop ports.");
            Assert.That(registry.FindInProcessDescriptor(AgentProviderIds.GitHubCopilotSubscription,
                AgentToolRegistry.GetCollectionSchemaToolName), Is.Null,
                "A amostragem de schema permanece fechada sem consentimento local dedicado.");
            Assert.That(registry.FindInProcessDescriptor(ExternalProviderId, AgentToolRegistry.GetQueryResultsToolName), Is.Null,
                "A exposição interna de consultas Mongo não é compartilhada com outros providers.");
            Assert.That(AgentProductToolNames.ReadTools.Where(AgentProductToolNames.IsCopilotDocumentRead)
                .All(name => registry.FindInProcessDescriptor(ExternalProviderId, name) is null), Is.True,
                "Leituras de documentos não são herdadas por outros providers.");
            Assert.That(registry.GetChannelDescriptors().Select(descriptor => descriptor.Name),
                Does.Not.Contain(AgentToolRegistry.GetQueryResultsToolName),
                "A exposição interna não libera a consulta para o broker externo.");
            Assert.That(claudeSessionTools.Any(name => AgentToolExposure.WriteReleaseOf(name) != AgentWriteToolRelease.None),
                Is.False, "Claude recebe apenas ferramentas de leitura.");
            // write:null: no write tool exists at any ingress, per-session tools included.
            Assert.That(registry.GetChannelDescriptors().Select(descriptor => descriptor.Risk), Is.All.EqualTo(AgentToolRisk.ReadOnly));
            Assert.That(registry.FindDescriptor(AgentToolRegistry.InsertOneToolName), Is.Null);
            // The per-session MCP channel is lazy: composing it starts no broker and enrolls no channel.
            Assert.That(provider.GetRequiredService<AgentMcpChannelProvisioner>().Broker, Is.Null);
            Assert.That(runtime, Is.SameAs(host), "Um único runtime por aplicação.");
            Assert.That(host.Runtime.ToolRegistry, Is.SameAs(registry));
            Assert.That(provider.GetRequiredService<IAgentToolBindingProvider>(), Is.InstanceOf<InternalAgentToolBindingProvider>());
            Assert.That(provider.GetRequiredService<IAgentContextProvider>(), Is.InstanceOf<AgentContextProvider>());
            Assert.That(catalog.List().Select(entry => entry.Descriptor.ProviderId), Is.EqualTo(new[] { LocalAgentProvider.Id }));
            // P7-L10-WIRE: recognizes only approvals frozen by the write coordinator; everything else stays fail-closed.
            Assert.That(authority, Is.InstanceOf<AgentWriteApprovalInteractionAuthority>());
        });

        // The desktop disposes the container synchronously at exit; an async-only runtime must not break it.
        Assert.DoesNotThrow(provider.Dispose);
    }

    [Test]
    public async Task FailClosedAuthoritiesNeverApproveOrAcceptExternalResults()
    {
        var authority = new FailClosedAgentInteractionAuthority();
        var consent = new FailClosedAgentSchemaSamplingConsentProvider();
        var session = AgentSessionId.New();
        var turn = AgentTurnId.New();
        var approval = AgentApprovalId.New();

        Assert.Multiple(async () =>
        {
            Assert.That(await authority.ValidateToolRequestAsync(session, turn, AgentToolCallId.New(), CancellationToken.None), Is.False);
            Assert.That(await authority.ValidateToolResultAsync(new AgentToolResult(session, turn, AgentToolCallId.New(),
                AgentToolResultStatus.Succeeded, "{}"), CancellationToken.None), Is.False);
            Assert.That(await authority.ValidateApprovalRequestAsync(session, turn, approval, CancellationToken.None), Is.False);
            Assert.That(await authority.ValidateApprovalDecisionAsync(new AgentApprovalDecision(session, turn, approval,
                AgentApprovalOutcome.Granted), CancellationToken.None), Is.False);
            Assert.That(await consent.HasLocalConsentAsync(new AgentSchemaSamplingRequest(Guid.NewGuid(), Guid.NewGuid(),
                Guid.NewGuid(), AgentOutputDestination.Local(), Guid.NewGuid(), Guid.NewGuid(), "db", "items", 20, 1),
                CancellationToken.None), Is.False);
        });
    }

    [Test]
    public async Task ComposedRuntimeRejectsApprovalRequestsWithoutATrustedApprover()
    {
        await using var composition = await AgentPlatformCompositionTestPlatformComposition.CreateAsync(AgentToolExposureStage.Metadata, withBroker: false);
        composition.Provider.RequestApproval = true;
        var session = await composition.Runtime.StartSessionAsync(new(ExternalProviderId), CancellationToken.None);

        var events = await composition.RunTurnAsync(session);

        Assert.Multiple(() =>
        {
            Assert.That(events.Any(item => item.Kind == AgentEventKind.ApprovalRequested), Is.False);
            Assert.That(events.Last().Outcome, Is.EqualTo(AgentTurnOutcome.Failed));
            Assert.That(events.Any(item => item is { Kind: AgentEventKind.AgentError, ErrorCode: "UntrustedApprovalRequest" }),
                Is.True, "Sem aprovador confiável a solicitação de aprovação é recusada, nunca simulada.");
        });
    }

    [Test]
    public async Task BrokerAndRuntimeResolveOneRegistryAndObserveTheSamePolicyChanges()
    {
        await using var composition = await AgentPlatformCompositionTestPlatformComposition.CreateAsync(AgentToolExposureStage.Metadata, withBroker: true);
        var services = composition.Services;
        var registry = services.GetRequiredService<IAgentToolRegistry>();
        var broker = services.GetRequiredService<AgentBrokerHost>();

        // AC-14, identity: one registry instance behind both ingresses, composed once.
        Assert.Multiple(() =>
        {
            Assert.That(broker.Registry, Is.SameAs(registry));
            Assert.That(composition.RuntimeHost.Runtime.ToolRegistry, Is.SameAs(registry));
            Assert.That(services.GetRequiredService<IAgentRuntime>(), Is.SameAs(composition.RuntimeHost));
        });

        var session = await composition.Runtime.StartSessionAsync(new(ExternalProviderId), CancellationToken.None);
        var sessionGuid = Guid.ParseExact(session.Value, "N");
        await broker.StartAsync();
        var channel = await composition.EnrollAsync();
        await using var peer = await RawBrokerPeer.ConnectAsync(composition.BrokerOptions!.WorkspaceId);
        Assert.That((await peer.AuthenticateAsync(channel.ChannelId, await composition.ProofAsync(channel)))?.Type,
            Is.EqualTo(AgentBrokerProtocol.MessageTypes.Authenticated));

        // 1. No grant anywhere: both ingresses deny before touching data.
        var runtimeDenied = await composition.CallToolAsync(session);
        var brokerDenied = await CallBrokerAsync(peer, 1);

        // 2. The in-process issuer's durable policy is only an empty anchor: a saved session grant must not
        //    authorize an unrelated provider turn. The authenticated broker uses its own channel-scoped grant.
        var internalPrincipal = await composition.Principals.GetInternalPrincipalIdAsync();
        await composition.Policies.SaveAsync(internalPrincipal,
            [composition.MetadataGrant(internalPrincipal, sessionGuid, AgentOutputDestination.ProviderExternal(ExternalProviderId))], 0);
        await composition.Policies.SaveAsync(channel.PrincipalId,
            [composition.MetadataGrant(channel.PrincipalId, channel.ChannelId,
                AgentOutputDestination.McpExternal(AgentBrokerProtocol.McpProviderId))], 0);
        var runtimeGranted = await composition.CallToolAsync(session);
        var brokerGranted = await CallBrokerAsync(peer, 2);

        // 3. Revocation through the same store is seen by both: the policy exists but no longer covers the connection,
        //    so list_connections omits it for either ingress (it only denies outright when the policy is missing).
        await composition.Policies.SaveAsync(internalPrincipal, [], 1);
        await composition.Policies.SaveAsync(channel.PrincipalId, [], 1);
        var runtimeRevoked = await composition.CallToolAsync(session);
        var brokerRevoked = await CallBrokerAsync(peer, 3);

        Assert.Multiple(() =>
        {
            Assert.That((runtimeDenied.Status, runtimeDenied.ErrorCode),
                Is.EqualTo((AgentToolResultStatus.Denied, (string?)"PermissionDenied")));
            Assert.That(brokerDenied.ErrorCode, Is.EqualTo(AgentBrokerProtocol.ErrorCodes.PermissionDenied));

            Assert.That((runtimeGranted.Status, runtimeGranted.ErrorCode),
                Is.EqualTo((AgentToolResultStatus.Denied, (string?)"PermissionDenied")));
            Assert.That(brokerGranted.Status, Is.EqualTo(AgentBrokerMessage.SucceededStatus));
            Assert.That(brokerGranted.StructuredContent!.Value.GetRawText(), Does.Contain(composition.Profile.Id.ToString("D"))
                .And.Not.Contain(composition.Profile.Name).And.Not.Contain("db.internal"),
                "Destino externo recebe apenas o alias por ID lógico.");

            Assert.That(runtimeRevoked.Status, Is.EqualTo(AgentToolResultStatus.Succeeded));
            Assert.That(brokerRevoked.Status, Is.EqualTo(AgentBrokerMessage.SucceededStatus));
            Assert.That(JsonNode.Parse(runtimeRevoked.Data!)!["connections"]!.AsArray(), Is.Empty);
            Assert.That(brokerRevoked.StructuredContent!.Value.GetProperty("connections").GetArrayLength(), Is.Zero);
        });
    }

    [Test]
    public async Task InternalBindingUsesTheInternalPrincipalTheProviderDestinationAndTheSharedScopeTable()
    {
        var internalPrincipal = new AgentPrincipal(Guid.NewGuid(), AgentPrincipalOrigin.Internal, 3);
        var authority = new IssuingAuthority { Result = AgentPrincipalIssueResult.Issued(internalPrincipal) };
        var external = new AgentPlatformCompositionTestToolCallingProvider(ExternalProviderId);
        var local = new AgentPlatformCompositionTestToolCallingProvider("local-fixture", isLocal: true);
        var bindings = new InternalAgentToolBindingProvider(authority, [external, local]);
        var session = AgentSessionId.New();
        var turn = AgentTurnId.New();

        var externalBinding = await bindings.ResolveAsync(session, turn, ExternalProviderId, AgentToolRegistry.GetQueryResultsToolName, CancellationToken.None);
        var localBinding = await bindings.ResolveAsync(session, turn, "local-fixture", AgentToolRegistry.ListConnectionsToolName, CancellationToken.None);
        var unknownProvider = await bindings.ResolveAsync(session, turn, "other", AgentToolRegistry.ListConnectionsToolName, CancellationToken.None);
        var unknownTool = await bindings.ResolveAsync(session, turn, ExternalProviderId, "drop_database", CancellationToken.None);
        var invalidSession = await bindings.ResolveAsync(new AgentSessionId("x"), turn, ExternalProviderId,
            AgentToolRegistry.ListConnectionsToolName, CancellationToken.None);

        authority.Result = AgentPrincipalIssueResult.Denied(AgentPrincipalIssueStatus.PolicyMissing);
        var notIssued = await bindings.ResolveAsync(session, turn, ExternalProviderId, AgentToolRegistry.ListConnectionsToolName, CancellationToken.None);
        authority.Result = AgentPrincipalIssueResult.Issued(new AgentPrincipal(Guid.NewGuid(), AgentPrincipalOrigin.External, 1));
        var externalOrigin = await bindings.ResolveAsync(session, turn, ExternalProviderId, AgentToolRegistry.ListConnectionsToolName, CancellationToken.None);
        authority.Failure = new InvalidOperationException("cofre indisponível");
        var failing = await bindings.ResolveAsync(session, turn, ExternalProviderId, AgentToolRegistry.ListConnectionsToolName, CancellationToken.None);
        var duplicated = await new InternalAgentToolBindingProvider(authority, [external, new AgentPlatformCompositionTestToolCallingProvider(ExternalProviderId, isLocal: true)])
            .ResolveAsync(session, turn, ExternalProviderId, AgentToolRegistry.ListConnectionsToolName, CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(externalBinding?.Principal, Is.SameAs(internalPrincipal));
            Assert.That(externalBinding?.Destination, Is.EqualTo(AgentOutputDestination.ProviderExternal(ExternalProviderId)));
            Assert.That(externalBinding?.OutputDataScope, Is.EqualTo(AgentOutputDataScope.DocumentValues));
            Assert.That(localBinding?.Destination, Is.EqualTo(AgentOutputDestination.Local()));
            Assert.That(localBinding?.OutputDataScope, Is.EqualTo(AgentOutputDataScope.Metadata));
            Assert.That(unknownProvider, Is.Null);
            Assert.That(unknownTool, Is.Null);
            Assert.That(invalidSession, Is.Null);
            Assert.That(notIssued, Is.Null, "Sem principal emitido não há binding.");
            Assert.That(externalOrigin, Is.Null, "O chat nativo só usa o principal interno.");
            Assert.That(failing, Is.Null, "Falha da autoridade nega.");
            Assert.That(duplicated, Is.Null, "ID duplicado não tem destino inequívoco.");
        });
    }

    [Test]
    public async Task ContextSharesOnlyConsentedLogicalFieldsAndRedactsConnectionStrings()
    {
        var profile = ConnectionProfile.Create("Produção interna", "mongodb://svc:senha@db.internal:27017");
        var context = new AgentContextProvider(new McpBrokerFixtureFixedProfiles(profile));
        var connection = profile.Id.ToString("N");

        var full = await context.CaptureAsync(new AgentContextCaptureRequest("tab-a", 4, connection, "shop", "orders",
            SelectedText: "db.orders.find() // mongodb+srv://svc:senha@cluster0.example/shop"), CancellationToken.None);
        var orphan = await context.CaptureAsync(new AgentContextCaptureRequest("tab-a", 5, null, "shop", "orders"), CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That((full.TabId, full.DocumentVersion), Is.EqualTo(("tab-a", 4L)));
            Assert.That(full.ConnectionId, Is.EqualTo(profile.Id.ToString("D")));
            Assert.That((full.DatabaseName, full.CollectionName), Is.EqualTo(("shop", "orders")));
            Assert.That(full.AuthorizedContext, Does.Contain(profile.Id.ToString("D")).And.Contain("[connection string removida]")
                .And.Contain("db.orders.find()"));
            Assert.That(full.AuthorizedContext, Does.Not.Contain("senha").And.Not.Contain(profile.Name)
                .And.Not.Contain("db.internal").And.Not.Contain("cluster0"));
            Assert.That((orphan.ConnectionId, orphan.DatabaseName, orphan.CollectionName, orphan.AuthorizedContext),
                Is.EqualTo(((string?)null, (string?)null, (string?)null, (string?)null)), "Sem conexão, o namespace não é compartilhado.");
        });

        Assert.Multiple(() =>
        {
            Assert.That(CodeOf(() => context.CaptureAsync(new("tab-a", 1, "mongodb://svc:senha@db.internal"), CancellationToken.None)),
                Is.EqualTo("ContextConnectionInvalid"), "Uma URI nunca é repassada como conexão.");
            Assert.That(CodeOf(() => context.CaptureAsync(new("tab-a", 1, Guid.NewGuid().ToString()), CancellationToken.None)),
                Is.EqualTo("ContextConnectionUnknown"));
            Assert.That(CodeOf(() => context.CaptureAsync(new("tab-a", 1, SelectedText: new string('x', AgentContextProvider.MaximumSharedTextChars + 1)),
                CancellationToken.None)), Is.EqualTo("ContextTooLarge"));
            Assert.That(CodeOf(() => context.CaptureAsync(new(" ", 1), CancellationToken.None)), Is.EqualTo("ContextInvalid"));
            Assert.That(CodeOf(() => new AgentContextProvider(new FailingProfiles()).CaptureAsync(new("tab-a", 1, connection),
                CancellationToken.None)), Is.EqualTo("ContextUnavailable"), "Falha de leitura é visível, não silenciosa.");
        });
    }

    private static string? CodeOf(Func<Task> capture) =>
        Assert.ThrowsAsync<AgentRuntimeException>(async () => await capture())?.Code;

    private static async Task<AgentBrokerMessage> CallBrokerAsync(RawBrokerPeer peer, long id)
    {
        await peer.CallAsync(id, AgentToolRegistry.ListConnectionsToolName, "{}");
        var answer = await peer.ReceiveAsync().WaitAsync(Wait);
        Assert.That(answer, Is.Not.Null, "O broker respondeu.");
        return answer!;
    }
}
