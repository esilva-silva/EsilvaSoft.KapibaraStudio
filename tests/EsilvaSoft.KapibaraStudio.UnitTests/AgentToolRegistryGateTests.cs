using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Application.Agents.Broker;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Infrastructure;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

/// <summary>Lote 2 gates: closed exposure, versioned schemas, channel binding, ingress equivalence and ledger.</summary>
[TestFixture]
public sealed class AgentToolRegistryGateTests
{
    private static readonly Guid InternalPrincipalId = Guid.Parse("0f2f7c0e-5a55-4c0b-9df4-7cb1e3a8e001");
    private static readonly Guid ExternalPrincipalId = Guid.Parse("0f2f7c0e-5a55-4c0b-9df4-7cb1e3a8e002");
    private static readonly Guid SessionId = Guid.Parse("9d1d9d7a-2b35-4e47-8f71-08a1a7e2a101");
    private static readonly Guid TurnId = Guid.Parse("9d1d9d7a-2b35-4e47-8f71-08a1a7e2a102");
    private static readonly Guid McpClientId = Guid.Parse("9d1d9d7a-2b35-4e47-8f71-08a1a7e2a103");
    private const string DocumentEjson =
        "{\"_id\":{\"$binary\":{\"base64\":\"ABEiM0RVZneImaq7zN3u/w==\",\"subType\":\"04\"}},\"big\":{\"$numberLong\":\"9007199254740993\"}}";

    private static readonly AgentAuditOutcome[] IntentThenDenied = [AgentAuditOutcome.Intent, AgentAuditOutcome.Denied];
    private static readonly string[] OnlyListConnections = ["list_connections"];
    private static readonly AgentPermission[] DocumentReadPermissions =
        [AgentPermission.ExecuteReadQueries, AgentPermission.ReadDocuments];
    private static readonly AgentPermission[] ExplainPermissions =
        [AgentPermission.ReadDiagnostics, AgentPermission.ExecuteReadQueries, AgentPermission.ReadDocuments];
    private static readonly string[] ChatThenMcpIdentifiers = ["openai", "openai", "claude-code", "claude-code"];
    private static readonly (AgentAuditOutcome, AgentAuditChannel)[] TwoExternalCalls =
    [
        (AgentAuditOutcome.Intent, AgentAuditChannel.ProviderExternal),
        (AgentAuditOutcome.Succeeded, AgentAuditChannel.ProviderExternal),
        (AgentAuditOutcome.Intent, AgentAuditChannel.McpExternal),
        (AgentAuditOutcome.Succeeded, AgentAuditChannel.McpExternal)
    ];

    private static readonly string[] AllReadTools =
        ["list_connections", "list_databases", "list_collections", "get_indexes", "get_search_indexes"];

    private static readonly string[] RemovedTools =
        ["mongo_find", "mongo_count", "mongo_distinct", "mongo_explain", "mongo_find_one", "get_document",
         "sample_documents", "get_collection_schema", "insert_one", "update_one", "delete_one", "create_index", "drop_index"];

    private static readonly string[] ChannelTools =
    [
        .. AllReadTools, "get_cached_schema", "get_workspace_context", "get_query_results",
        "get_query_diagnostics", "propose_file_edit", "create_workspace_file", "approve"
    ];

    [TestCase("shared")]
    [TestCase("local")]
    [TestCase("copilot")]
    [TestCase("claude")]
    [TestCase("closed")]
    public void ChannelCatalogPublishesOnlyItsOwnSchemasAndPermissions(string channel)
    {
        using var rig = new AgentSessionToolsTestRig(withConfirmationPort: false);
        var creator = new Creator();
        var ports = new AgentSessionToolPorts(rig.Sessions)
        {
            WorkspaceContext = rig.Workspace, MetadataCache = rig.Cache, ProposalSink = rig.Sink,
            FileCreator = creator, NativeChatTurnScopes = rig.NativeChatScopes
        };
        const string local = "local";
        const string copilot = AgentProviderIds.GitHubCopilotSubscription;
        const string claude = AgentProviderIds.ClaudeCodeSubscription;
        string[] inProcessProviders = [local, copilot, "other"];
        string[] sessionProviders = [claude, "other"];
        foreach (var stage in Enum.GetValues<AgentToolExposureStage>())
        {
            var exposure = AgentToolExposure.Through(stage);
            AgentToolExposure For(string name) => name == channel ? exposure : AgentToolExposure.None;
            var registry = new AgentToolRegistry(rig.Profiles, rig.Policies, new AgentPermissionEvaluator(rig.Policies),
                rig.Audit, metadata: rig.Metadata, indexes: rig.Indexes, principalAuthority: rig.Authority,
                sessionTools: ports, exposure: For("shared"), inProcessExposure: For("shared"),
                localExposure: For(local), copilotExposure: For("copilot"), claudeExposure: For("claude"));
            var opened = stage != AgentToolExposureStage.None;
            var shared = opened && channel == "shared";
            Assert.That(registry.GetDescriptors().Select(d => d.Name),
                Is.EquivalentTo(shared ? AllReadTools : Array.Empty<string>()));
            CheckProjection(registry.GetChannelDescriptors(), shared, false,
                registry.GetInputSchemaJson, registry.GetOutputSchemaJson);
            foreach (var provider in inProcessProviders)
            {
                var enabled = opened && (channel == local && provider == local ||
                    channel == "copilot" && provider == copilot);
                CheckProjection(registry.GetInProcessDescriptors(provider), enabled, true,
                    name => registry.GetInProcessInputSchemaJson(provider, name),
                    name => registry.GetInProcessOutputSchemaJson(provider, name));
            }
            foreach (var provider in sessionProviders)
            {
                CheckProjection(registry.GetSessionChannelDescriptors(provider),
                    shared || opened && channel == "claude" && provider == claude, false,
                    name => registry.GetSessionChannelInputSchemaJson(provider, name),
                    name => registry.GetSessionChannelOutputSchemaJson(provider, name));
            }
        }
        Assert.That(rig.Metadata.Calls + creator.Calls + rig.Audit.Events.Count, Is.Zero);
    }

    private static void CheckProjection(IReadOnlyList<AgentToolDescriptor> descriptors, bool enabled,
        bool inProcess, Func<string, string?> input, Func<string, string?> output)
    {
        var expected = ChannelTools.Where(name => enabled && (!inProcess || name != "approve")).ToArray();
        Assert.That(descriptors.Select(d => d.Name), Is.EquivalentTo(expected));
        foreach (var name in ChannelTools.Except(expected).Concat(RemovedTools))
        {
            Assert.That(input(name), Is.Null, name);
            Assert.That(output(name), Is.Null, name);
        }
        foreach (var item in descriptors)
        {
            var version = item.Name == "get_indexes" ? 2 : 1;
            var risk = item.Name == "create_workspace_file" ? AgentToolRisk.Write : AgentToolRisk.ReadOnly;
            AgentPermission[] permissions = item.Name switch
            {
                "create_workspace_file" => [AgentPermission.CreateWorkspaceFiles],
                "get_cached_schema" => [AgentPermission.ReadSchema],
                "get_query_results" => [AgentPermission.ReadDocuments],
                "get_query_diagnostics" => [AgentPermission.ReadDiagnostics, AgentPermission.ReadDocuments],
                _ => [AgentPermission.ReadMetadata]
            };
            Assert.That(item.Version, Is.EqualTo(version), item.Name);
            Assert.That(item.Risk, Is.EqualTo(risk), item.Name);
            Assert.That(item.RequiredPermissions, Is.EqualTo(permissions), item.Name);
            foreach (var (kind, json) in new[] { ("input", input(item.Name)), ("output", output(item.Name)) })
            {
                Assert.That(json, Is.Not.Null, item.Name);
                using var schema = JsonDocument.Parse(json!);
                Assert.That(schema.RootElement.GetProperty("$id").GetString(),
                    Is.EqualTo($"urn:esilvasoft:kapibarastudio:agent-tool:{item.Name}:v{version}:{kind}"));
            }
        }
    }

    [TestCase(AgentPrincipalOrigin.Internal)]
    [TestCase(AgentPrincipalOrigin.External)]
    public async Task RemovedToolsCannotBeDiscoveredOrInvokedAtAnyLegacyReleaseStage(AgentPrincipalOrigin origin)
    {
        var profile = Connection();
        var profiles = new CountingProfiles(profile);
        var policies = new MapPolicyProvider();
        var audit = new MemoryAudit();
        var find = new CountingFind();
        var destination = origin == AgentPrincipalOrigin.Internal
            ? AgentOutputDestination.Local() : AgentOutputDestination.McpExternal("claude-code");
        var context = new AgentInvocationContext(origin == AgentPrincipalOrigin.Internal ? null : "claude-code",
            origin == AgentPrincipalOrigin.Internal ? null : McpClientId, SessionId, TurnId);
        foreach (var stage in Enum.GetValues<AgentToolExposureStage>())
        {
            var registry = FullRegistry(profiles, policies, audit, find, AgentToolExposure.Through(stage));
            foreach (var name in RemovedTools)
            {
                var result = await registry.InvokeAsync(new AgentPrincipal(InternalPrincipalId, origin, 1), context,
                    destination, AgentOutputDataScope.DocumentValues, name, "{}");
                Assert.Multiple(() =>
                {
                    Assert.That(result.ErrorCode, Is.EqualTo("UnknownTool"), $"{stage}:{name}");
                    Assert.That(registry.FindDescriptor(name), Is.Null);
                    Assert.That(registry.GetInputSchemaJson(name), Is.Null);
                    Assert.That(registry.GetOutputSchemaJson(name), Is.Null);
                    Assert.That(registry.FindInProcessDescriptor(AgentProviderIds.GitHubCopilotSubscription, name), Is.Null);
                    Assert.That(registry.GetSessionChannelInputSchemaJson(AgentProviderIds.ClaudeCodeSubscription, name), Is.Null);
                    Assert.That(AgentToolExposure.StageOf(name), Is.Null);
                });
            }
        }
        Assert.That(profiles.Calls + policies.Calls + audit.Events.Count + find.Calls, Is.Zero);
    }

    [Test]
    public async Task RegistryIsClosedByDefaultAndUnreleasedToolsTouchNothing()
    {
        var profile = Connection();
        var profiles = new CountingProfiles(profile);
        var policies = new MapPolicyProvider();
        var audit = new MemoryAudit();
        var find = new CountingFind();
        var registry = new AgentToolRegistry(profiles, policies, new AgentPermissionEvaluator(policies), audit,
            metadata: new NoMetadata(), find: find);

        var result = await registry.InvokeAsync(Internal(1), Context(), AgentOutputDestination.Local(),
            AgentOutputDataScope.Metadata, AgentToolRegistry.ListConnectionsToolName, "{}");

        Assert.Multiple(() =>
        {
            Assert.That(registry.ExposureStage, Is.EqualTo(AgentToolExposureStage.None));
            Assert.That(registry.GetDescriptors(), Is.Empty);
            Assert.That(AllReadTools.Select(registry.FindDescriptor), Is.All.Null);
            Assert.That(AllReadTools.Select(registry.GetInputSchemaJson), Is.All.Null);
            Assert.That(AllReadTools.Select(registry.GetOutputSchemaJson), Is.All.Null);
            Assert.That(result.ErrorCode, Is.EqualTo("UnknownTool"));
            Assert.That(profiles.Calls + policies.Calls + audit.Events.Count + find.Calls, Is.Zero);
        });
    }

    [TestCase(LocalAgentProvider.Id, false)]
    [TestCase(AgentProviderIds.GitHubCopilotSubscription, false)]
    [TestCase(LocalAgentProvider.Id, true)]
    [TestCase(AgentProviderIds.GitHubCopilotSubscription, true)]
    public async Task NativeTurnUsesItsOwnCatalogEvenWhenSharedMetadataIsOpen(string providerId, bool enabled)
    {
        const string tool = AgentToolRegistry.ListConnectionsToolName;
        var profile = Connection();
        var profiles = new CountingProfiles(profile);
        var policies = new MapPolicyProvider();
        var audit = new MemoryAudit();
        var turns = new AgentNativeChatTurnScopeRegistry();
        var local = providerId == LocalAgentProvider.Id;
        var destination = local ? AgentOutputDestination.Local() : AgentOutputDestination.ProviderExternal(providerId);
        var permissions = AgentProviderPermissions.Default(providerId) with
        {
            ExternalDestinationConsentAt = local ? null : DateTimeOffset.UtcNow,
            EnabledReadTools = OnlyListConnections
        };
        var plan = AgentModePolicy.Plan(AgentOperationMode.Agent, permissions, new AgentPlatformFacts(false, true, false),
            requireExternalDestinationConsent: !local);
        Assert.That(plan.ProductTools, Does.Contain(tool));
        Assert.That(turns.Register(new AgentNativeChatTurnScope(SessionId, TurnId, providerId, plan, permissions, null)), Is.True);
        policies.Set(InternalPrincipalId, 1,
            [new AgentPermissionGrant(InternalPrincipalId, AgentInvocationScope.ForTurn(SessionId, TurnId),
                profile.SourceGenerationId!.Value, AgentPermission.ReadMetadata,
                AgentNamespaceScope.ForConnection(profile.Id), destination, AgentOutputDataScope.Metadata)]);
        var shared = AgentToolExposure.Through(AgentToolExposureStage.Metadata);
        var registry = new AgentToolRegistry(profiles, policies, new AgentPermissionEvaluator(policies), audit,
            exposure: shared, principalAuthority: new TestAgentPrincipalAuthority(),
            sessionTools: new AgentSessionToolPorts(new AgentMcpSessionRegistry()) { NativeChatTurnScopes = turns },
            localExposure: local && !enabled ? AgentToolExposure.None : shared,
            copilotExposure: !local && !enabled ? AgentToolExposure.None : shared);
        Assert.That(registry.FindDescriptor(tool), Is.Not.Null);
        Assert.That(registry.FindInProcessDescriptor(providerId, tool) is not null, Is.EqualTo(enabled));

        var result = await registry.InvokeAsync(Internal(1), new AgentInvocationContext(providerId, null, SessionId, TurnId),
            destination, AgentOutputDataScope.Metadata, tool, "{}");

        if (enabled)
        {
            Assert.That(result.Succeeded, Is.True, result.ErrorCode);
            Assert.That(result.StructuredContentJson, Does.Contain(profile.Id.ToString("D")));
            return;
        }
        Assert.Multiple(() =>
        {
            Assert.That(result.ErrorCode, Is.EqualTo("UnknownTool"));
            Assert.That(result.StructuredContentJson, Is.Null);
            Assert.That(profiles.Calls + policies.Calls + audit.Events.Count, Is.Zero);
        });
    }

    [TestCase(LocalAgentProvider.Id)]
    [TestCase(AgentProviderIds.GitHubCopilotSubscription)]
    public async Task NativeTurnRemovedDuringSuccessAuditCannotReleaseThroughSharedMetadata(string providerId)
    {
        var profile = Connection();
        var turns = new AgentNativeChatTurnScopeRegistry();
        var local = providerId == LocalAgentProvider.Id;
        var destination = local ? AgentOutputDestination.Local() : AgentOutputDestination.ProviderExternal(providerId);
        var permissions = AgentProviderPermissions.Default(providerId) with
        {
            ExternalDestinationConsentAt = local ? null : DateTimeOffset.UtcNow,
            EnabledReadTools = OnlyListConnections
        };
        var plan = AgentModePolicy.Plan(AgentOperationMode.Agent, permissions, new AgentPlatformFacts(false, true, false),
            requireExternalDestinationConsent: !local);
        Assert.That(turns.Register(new AgentNativeChatTurnScope(SessionId, TurnId, providerId, plan, permissions, null)), Is.True);
        var removed = false;
        var audit = new RecordingAuditRepository
        {
            AppendHandler = (entry, _) =>
            {
                if (entry.Outcome == AgentAuditOutcome.Succeeded)
                    removed = turns.Remove(SessionId, TurnId);
                return Task.CompletedTask;
            }
        };
        var policies = MetadataPolicy(profile, destination);
        var registry = new AgentToolRegistry(new CountingProfiles(profile), policies, new AgentPermissionEvaluator(policies), audit,
            exposure: AgentToolExposure.Through(AgentToolExposureStage.Metadata),
            principalAuthority: new TestAgentPrincipalAuthority(),
            sessionTools: new AgentSessionToolPorts(new AgentMcpSessionRegistry()) { NativeChatTurnScopes = turns });

        var result = await registry.InvokeAsync(Internal(1), new AgentInvocationContext(providerId, null, SessionId, TurnId),
            destination, AgentOutputDataScope.Metadata, AgentToolRegistry.ListConnectionsToolName, "{}");

        Assert.Multiple(() =>
        {
            Assert.That(removed, Is.True);
            Assert.That(result.ErrorCode, Is.EqualTo("PermissionDenied"));
            Assert.That(result.StructuredContentJson, Is.Null);
            Assert.That(audit.Events, Has.Count.EqualTo(3));
            Assert.That(audit.Events[^1].Outcome, Is.EqualTo(AgentAuditOutcome.Denied));
            Assert.That(audit.Events[^1].OutputBytes, Is.Zero);
        });
    }

    [TestCase(LocalAgentProvider.Id)]
    [TestCase(AgentProviderIds.GitHubCopilotSubscription)]
    public async Task SharedMetadataWithoutNativeTurnPortKeepsItsExistingGrant(string providerId)
    {
        var profile = Connection();
        var destination = providerId == LocalAgentProvider.Id
            ? AgentOutputDestination.Local() : AgentOutputDestination.ProviderExternal(providerId);
        var policies = MetadataPolicy(profile, destination);
        var registry = new AgentToolRegistry(new CountingProfiles(profile), policies, new AgentPermissionEvaluator(policies),
            new MemoryAudit(), exposure: AgentToolExposure.Through(AgentToolExposureStage.Metadata),
            principalAuthority: new TestAgentPrincipalAuthority());

        var result = await registry.InvokeAsync(Internal(1), new AgentInvocationContext(providerId, null, SessionId, TurnId),
            destination, AgentOutputDataScope.Metadata, AgentToolRegistry.ListConnectionsToolName, "{}");

        Assert.That(result.Succeeded, Is.True, result.ErrorCode);
        Assert.That(result.StructuredContentJson, Does.Contain(profile.Id.ToString("D")));
    }

    private static MapPolicyProvider MetadataPolicy(ConnectionProfile profile, AgentOutputDestination destination)
    {
        var policies = new MapPolicyProvider();
        policies.Set(InternalPrincipalId, 1,
            [new AgentPermissionGrant(InternalPrincipalId, AgentInvocationScope.ForTurn(SessionId, TurnId),
                profile.SourceGenerationId!.Value, AgentPermission.ReadMetadata,
                AgentNamespaceScope.ForConnection(profile.Id), destination, AgentOutputDataScope.Metadata)]);
        return policies;
    }

    [Test]
    public void ToolsWithoutComposedHandlersAreNotDiscoverableEvenWhenReleased()
    {
        var policies = new MapPolicyProvider();
        var registry = new AgentToolRegistry(new CountingProfiles(), policies, new AgentPermissionEvaluator(policies),
            new MemoryAudit(), exposure: AgentToolExposure.Through(AgentToolExposureStage.DerivedReads),
            principalAuthority: new TestAgentPrincipalAuthority());

        Assert.That(registry.GetDescriptors().Select(item => item.Name), Is.EqualTo(OnlyListConnections));
        Assert.That(AgentToolExposure.StageOf("run_command"), Is.Null);
        Assert.That(AgentToolExposure.Through(AgentToolExposureStage.DerivedReads).Exposes("run_command"), Is.False);
    }

    [Test]
    public void EveryReleasedSchemaIsVersionedAndClosedAtEveryObjectLevel()
    {
        var registry = FullRegistry(new CountingProfiles(), new MapPolicyProvider(), new MemoryAudit(), new CountingFind(),
            AgentToolExposure.Through(AgentToolExposureStage.DerivedReads));
        var descriptors = registry.GetDescriptors();

        Assert.That(descriptors.Select(item => item.Name), Is.EquivalentTo(AllReadTools));
        foreach (var descriptor in descriptors)
        {
            foreach (var (kind, json) in new[]
                     { ("input", registry.GetInputSchemaJson(descriptor.Name)),
                       ("output", registry.GetOutputSchemaJson(descriptor.Name)) })
            {
                Assert.That(json, Is.Not.Null, descriptor.Name);
                using var schema = JsonDocument.Parse(json!);
                var root = schema.RootElement;
                Assert.Multiple(() =>
                {
                    Assert.That(root.GetProperty("$id").GetString(), Is.EqualTo(
                        $"urn:esilvasoft:kapibarastudio:agent-tool:{descriptor.Name}:v{descriptor.Version}:{kind}"));
                    Assert.That(root.GetProperty("type").GetString(), Is.EqualTo("object"), descriptor.Name);
                    Assert.That(OpenObjectPaths(root, "$"), Is.Empty, $"{descriptor.Name} {kind}");
                });
            }
            Assert.That(descriptor.Risk, Is.EqualTo(AgentToolRisk.ReadOnly), descriptor.Name);
        }
    }

    private static AgentToolRegistryGateTestCopilotReadScenario CopilotReadRig(AgentConfirmationCategories confirmations,
        IAgentToolConfirmationPrompt? prompt, IAgentAuditRepository? auditOverride = null, TimeSpan? approvalTimeout = null,
        IAgentPrincipalAuthority? principalAuthority = null, string toolName = AgentToolRegistry.MongoFindToolName,
        bool includeDiagnosticsGrant = true, int? maximumCalls = 100)
    {
        var profile = Connection();
        var profiles = new CountingProfiles(profile);
        var policies = new MapPolicyProvider();
        var audit = new MemoryAudit();
        var find = new CountingFind { Documents = [DocumentEjson] };
        var distinct = new CountingDistinct();
        var explain = new CountingExplain();
        var turns = new AgentNativeChatTurnScopeRegistry();
        var destination = AgentOutputDestination.ProviderExternal(AgentProviderIds.GitHubCopilotSubscription);
        var permissions = AgentProviderPermissions.Default(AgentProviderIds.GitHubCopilotSubscription) with
        {
            MaximumToolCallsPerTurn = maximumCalls,
            ExternalDestinationConsentAt = DateTimeOffset.UtcNow,
            EnabledReadTools = [toolName],
            ConnectionScope = AgentConnectionScope.Selected,
            SelectedConnectionIds = [profile.Id],
            DataSending = new AgentDataSendingPermissions { MongoDocuments = true },
            ConfirmationCategories = confirmations
        };
        var plan = AgentModePolicy.Plan(AgentOperationMode.Agent, permissions, new AgentPlatformFacts(false, true, false));
        turns.Register(new AgentNativeChatTurnScope(SessionId, TurnId, AgentProviderIds.GitHubCopilotSubscription,
            plan, permissions, null) { ConversationId = Guid.NewGuid() });
        var requiredPermissions = toolName == AgentToolRegistry.MongoExplainToolName && includeDiagnosticsGrant
            ? ExplainPermissions : DocumentReadPermissions;
        policies.Set(InternalPrincipalId, 5, [.. requiredPermissions
            .Select(permission => new AgentPermissionGrant(InternalPrincipalId,
                AgentInvocationScope.ForTurn(SessionId, TurnId), profile.SourceGenerationId!.Value, permission,
                AgentNamespaceScope.ForCollection(profile.Id, "app", "items"), destination,
                AgentOutputDataScope.DocumentValues))]);
        var registry = new AgentToolRegistry(profiles, policies, new AgentPermissionEvaluator(policies), auditOverride ?? audit,
            metadata: new NoMetadata(), schemaSamplingConsent: new DenySchemaConsent(), find: find,
            count: new CountingCount(), distinct: distinct, indexes: new NoIndexes(), explain: explain,
            exposure: AgentToolExposure.None, principalAuthority: principalAuthority ?? new TestAgentPrincipalAuthority(),
            sessionTools: new AgentSessionToolPorts(new AgentMcpSessionRegistry())
            {
                NativeChatTurnScopes = turns,
                ConfirmationPrompt = prompt,
                ApprovalTimeout = approvalTimeout ?? TimeSpan.FromSeconds(45)
            }, copilotExposure: AgentToolExposure.Through(AgentToolExposureStage.DerivedReads));
        var context = new AgentInvocationContext(AgentProviderIds.GitHubCopilotSubscription, null, SessionId, TurnId);
        return new AgentToolRegistryGateTestCopilotReadScenario(profile, destination, context, registry, find, distinct, explain, audit,
            prompt as RecordingConfirmation);
    }

    [Test]
    public void RegistryWithoutChannelAuthorityExposesNothing()
    {
        var policies = new MapPolicyProvider();
        var registry = new AgentToolRegistry(new CountingProfiles(), policies, new AgentPermissionEvaluator(policies),
            new MemoryAudit(), find: new CountingFind(),
            exposure: AgentToolExposure.Through(AgentToolExposureStage.DerivedReads));

        Assert.That(registry.GetDescriptors(), Is.Empty);
        Assert.That(registry.GetInputSchemaJson(AgentToolRegistry.ListConnectionsToolName), Is.Null);
    }

    private static IEnumerable<string> OpenObjectPaths(JsonElement node, string path)
    {
        if (node.ValueKind == JsonValueKind.Array)
        {
            var index = 0;
            foreach (var item in node.EnumerateArray())
                foreach (var open in OpenObjectPaths(item, $"{path}[{index++}]")) yield return open;
            yield break;
        }
        if (node.ValueKind != JsonValueKind.Object) yield break;
        var isObject = node.TryGetProperty("type", out var type) &&
            (type.ValueKind == JsonValueKind.String && type.GetString() == "object" ||
             type.ValueKind == JsonValueKind.Array && type.EnumerateArray().Any(item => item.GetString() == "object"));
        if (isObject && (!node.TryGetProperty("additionalProperties", out var additional) ||
                         additional.ValueKind != JsonValueKind.False))
            yield return path;
        foreach (var property in node.EnumerateObject())
            foreach (var open in OpenObjectPaths(property.Value, path + "." + property.Name)) yield return open;
    }

    private static AgentToolRegistry FullRegistry(IConnectionProfileRepository profiles,
        IAgentAuthorizationPolicyProvider policies, IAgentAuditRepository audit, IAgentMongoFindSource find,
        AgentToolExposure exposure, IAgentPrincipalAuthority? authority = null) =>
        new(profiles, policies, new AgentPermissionEvaluator(policies), audit, metadata: new NoMetadata(),
            schemaSamplingConsent: new DenySchemaConsent(), find: find, count: new CountingCount(),
            distinct: new CountingDistinct(), indexes: new NoIndexes(), explain: new NoExplain(), exposure: exposure,
            principalAuthority: authority ?? new TestAgentPrincipalAuthority());

    private static ConnectionProfile Connection() =>
        ConnectionProfile.Create("Gate", "mongodb://localhost:27017") with { SourceGenerationId = Guid.NewGuid() };

    private static AgentPrincipal Internal(long revision) =>
        new(InternalPrincipalId, AgentPrincipalOrigin.Internal, revision);

    private static AgentPrincipal External(long revision) =>
        new(ExternalPrincipalId, AgentPrincipalOrigin.External, revision);

    private static AgentInvocationContext Context() => new(null, null, SessionId, TurnId);

    private static AgentPermissionGrant[] FindGrants(Guid principalId, ConnectionProfile profile,
        AgentOutputDestination destination) =>
        [.. new[] { AgentPermission.ExecuteReadQueries, AgentPermission.ReadDocuments }.Select(permission =>
            new AgentPermissionGrant(principalId, AgentInvocationScope.ForSession(SessionId),
                profile.SourceGenerationId!.Value, permission,
                AgentNamespaceScope.ForCollection(profile.Id, "app", "items"), destination,
                AgentOutputDataScope.DocumentValues))];

    private static string FindArguments(ConnectionProfile profile, string filter, bool includeLimit = true) =>
        includeLimit
            ? JsonSerializer.Serialize(new { connectionId = profile.Id, database = "app", collection = "items",
                filterEjson = filter, limit = 5 })
            : JsonSerializer.Serialize(new { connectionId = profile.Id, database = "app", collection = "items",
                filterEjson = filter });
}
