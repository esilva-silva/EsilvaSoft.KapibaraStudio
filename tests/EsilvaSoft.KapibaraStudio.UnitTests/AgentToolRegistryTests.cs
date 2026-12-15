using System.Text;
using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

[TestFixture]
public sealed class AgentToolRegistryTests
{
    private static readonly Guid PrincipalId = Guid.Parse("a1fba9ce-c3c4-4ee0-8c74-3e74cfc8f4a1");
    private static readonly string[] SummaryPropertyNames = ["id", "name", "readOnly"];
    private static readonly string[] AllowedDatabaseName = ["allowed"];
    private static readonly string[] VisibleCollectionName = ["visible"];
    private static readonly string[] IndexSummaryPropertyNames = ["name", "keyFields", "keyDirections", "unique", "sparse", "hidden", "ttlSeconds", "partialFilterFields"];
    private static readonly string[] DatabaseAuditToolNames = ["list_databases", "list_databases"];
    private static readonly AgentAuditOutcome[] CancelledAuditOutcomes =
        [AgentAuditOutcome.Intent, AgentAuditOutcome.Cancelled];
    private static readonly Guid SessionId = Guid.Parse("a6284a92-6942-4bd6-846a-cf879b08f17e");
    private static readonly Guid TurnId = Guid.Parse("6b8097c6-8313-4ed6-9a02-2e657fd9a387");
    private static readonly AgentPermission[] ExplainPermissions =
        [AgentPermission.ReadDiagnostics, AgentPermission.ExecuteReadQueries, AgentPermission.ReadDocuments];
    private static AgentOutputDestination LocalDestination => AgentOutputDestination.Local();
    private static AgentOutputDataScope Metadata => AgentOutputDataScope.Metadata;

    [Test]
    public async Task TurnQuotaDeniesTheTwentyFirstAuditableCallBeforeProfileAccess()
    {
        var profiles = new StubProfileRepository([]);
        var policy = Policy(104);
        var provider = new CountingPolicyProvider(policy);
        var audit = new RecordingAuditRepository();
        var registry = Registry(profiles, provider, new AgentPermissionEvaluator(provider), audit: audit);

        for (var i = 0; i < 20; i++)
        {
            var admitted = await registry.InvokeAsync(Principal(104), Context(), LocalDestination,
                Metadata, AgentToolRegistry.ListConnectionsToolName, "{}");
            Assert.That(admitted.Succeeded, Is.True, $"Call {i + 1} should be admitted.");
        }
        var profileReads = profiles.GetAllCalls;
        var denied = await registry.InvokeAsync(Principal(104), Context(), LocalDestination,
            Metadata, AgentToolRegistry.ListConnectionsToolName, "{}");

        Assert.That(denied.ErrorCode, Is.EqualTo("ToolCallLimitExceeded"));
        Assert.That(profiles.GetAllCalls, Is.EqualTo(profileReads));
        Assert.That(audit.Events[^2].Outcome, Is.EqualTo(AgentAuditOutcome.Intent));
        Assert.That(audit.Events[^1].Outcome, Is.EqualTo(AgentAuditOutcome.Denied));
        Assert.That(audit.Events[^1].DecisionReason, Is.EqualTo(AgentAuditDecisionReason.LimitExceeded));
        var recovered = await registry.InvokeAsync(Principal(104), new AgentInvocationContext(null, null, SessionId, Guid.NewGuid()),
            LocalDestination, Metadata, AgentToolRegistry.ListConnectionsToolName, "{}");
        Assert.That(recovered.Succeeded, Is.True, recovered.ErrorCode);
        Assert.That(profiles.GetAllCalls, Is.GreaterThan(profileReads));
    }

    [Test]
    public async Task ListConnectionsRequiresClosedEmptyObjectAndKnownTool()
    {
        var profiles = new StubProfileRepository([]);
        var policy = Policy(4);
        var registry = Registry(profiles, new SequencePolicyProvider(policy), new AgentPermissionEvaluator(new SequencePolicyProvider(policy)));
        var principal = Principal(4);

        var extra = await registry.InvokeAsync(principal, Context(), LocalDestination, Metadata, AgentToolRegistry.ListConnectionsToolName, "{\"approved\":true}");
        var control = await registry.InvokeAsync(principal, Context(), LocalDestination, Metadata, AgentToolRegistry.ListConnectionsToolName, "{\"principalId\":\"spoof\"}");
        var unknown = await registry.InvokeAsync(principal, Context(), LocalDestination, Metadata, "run_command", "{}");

        Assert.Multiple(() =>
        {
            Assert.That(extra.ErrorCode, Is.EqualTo("InvalidArguments"));
            Assert.That(control.ErrorCode, Is.EqualTo("InvalidArguments"));
            Assert.That(unknown.ErrorCode, Is.EqualTo("UnknownTool"));
            Assert.That(profiles.GetAllCalls, Is.Zero);
        });
    }

    [Test]
    public async Task MissingOrUnreadablePolicyDeniesBeforeEnumeratingProfiles()
    {
        var profiles = new StubProfileRepository([Connection("restrita")]);
        var missingProvider = new SequencePolicyProvider([null]);
        var missing = Registry(profiles, missingProvider, new AgentPermissionEvaluator(missingProvider));
        var unreadableProvider = new SequencePolicyProvider(true);
        var unreadable = Registry(profiles, unreadableProvider, new AgentPermissionEvaluator(unreadableProvider));

        var missingResult = await missing.InvokeAsync(Principal(5), Context(), LocalDestination, Metadata, AgentToolRegistry.ListConnectionsToolName, "{}");
        var unreadableResult = await unreadable.InvokeAsync(Principal(5), Context(), LocalDestination, Metadata, AgentToolRegistry.ListConnectionsToolName, "{}");

        Assert.Multiple(() =>
        {
            Assert.That(missingResult.ErrorCode, Is.EqualTo("PermissionDenied"));
            Assert.That(unreadableResult.ErrorCode, Is.EqualTo("PermissionDenied"));
            Assert.That(profiles.GetAllCalls, Is.Zero);
        });
    }

    [Test]
    public async Task ListConnectionsReturnsOnlyProfilesWithExplicitConnectionGrantAndAllowlistedFields()
    {
        var allowed = Connection("permitida") with
        {
            ConnectionString = "mongodb://user:uri-canary@mongo-host:27017",
            Environment = "environment-canary",
            TargetHost = "target-canary",
            Tags = "tag-canary",
            Folder = "folder-canary"
        };
        var denied = Connection("negada");
        var policy = Policy(8, Grant(allowed));
        var provider = new SequencePolicyProvider(policy);
        var profiles = new StubProfileRepository([allowed, denied]);
        var registry = Registry(profiles, provider, new AgentPermissionEvaluator(provider));

        var result = await registry.InvokeAsync(Principal(8), Context(), LocalDestination, Metadata, AgentToolRegistry.ListConnectionsToolName, "{}");

        Assert.That(result.Succeeded, Is.True);
        using var output = JsonDocument.Parse(result.StructuredContentJson!);
        var root = output.RootElement;
        var items = root.GetProperty("connections").EnumerateArray().ToArray();
        Assert.Multiple(() =>
        {
            Assert.That(items, Has.Length.EqualTo(1));
            Assert.That(items[0].GetProperty("id").GetString(), Is.EqualTo(allowed.Id.ToString()));
            Assert.That(items[0].GetProperty("name").GetString(), Is.EqualTo("permitida"));
            Assert.That(items[0].GetProperty("readOnly").GetBoolean(), Is.False);
            Assert.That(items[0].EnumerateObject().Select(property => property.Name), Is.EquivalentTo(SummaryPropertyNames));
            Assert.That(result.StructuredContentJson, Does.Not.Contain("uri-canary"));
            Assert.That(result.StructuredContentJson, Does.Not.Contain("mongo-host"));
            Assert.That(result.StructuredContentJson, Does.Not.Contain("environment-canary"));
            Assert.That(result.StructuredContentJson, Does.Not.Contain("target-canary"));
            Assert.That(result.StructuredContentJson, Does.Not.Contain("tag-canary"));
            Assert.That(result.StructuredContentJson, Does.Not.Contain("folder-canary"));
        });
    }

    [Test]
    public async Task ListConnectionsCapsAuthorizedProfilesAndMarksTruncation()
    {
        var all = Enumerable.Range(0, 201).Select(index => Connection($"conexao-{index:D3}")).ToArray();
        var policy = Policy(9, all.Select(Grant).ToArray());
        var provider = new SequencePolicyProvider(policy);
        var registry = Registry(new StubProfileRepository(all), provider, new AgentPermissionEvaluator(provider));

        var result = await registry.InvokeAsync(Principal(9), Context(), LocalDestination, Metadata, AgentToolRegistry.ListConnectionsToolName, "{}");

        Assert.That(result.Succeeded, Is.True);
        using var output = JsonDocument.Parse(result.StructuredContentJson!);
        Assert.Multiple(() =>
        {
            Assert.That(output.RootElement.GetProperty("connections").GetArrayLength(), Is.EqualTo(200));
            Assert.That(output.RootElement.GetProperty("truncated").GetBoolean(), Is.True);
        });
    }

    [Test]
    public async Task ListConnectionsTruncatesAtUtf8ItemBoundariesAndNeverReturnsPartialJson()
    {
        var small = Connection("pequena");
        var tooLarge = Connection(string.Concat(Enumerable.Repeat("😀", 70_000)));
        var policy = Policy(14, Grant(small), Grant(tooLarge));
        var provider = new SequencePolicyProvider(policy);
        var registry = Registry(new StubProfileRepository([small, tooLarge]), provider, new AgentPermissionEvaluator(provider));

        var result = await registry.InvokeAsync(Principal(14), Context(), LocalDestination, Metadata, AgentToolRegistry.ListConnectionsToolName, "{}");

        Assert.That(result.Succeeded, Is.True);
        Assert.That(Encoding.UTF8.GetByteCount(result.StructuredContentJson!), Is.LessThanOrEqualTo(256 * 1024));
        using var output = JsonDocument.Parse(result.StructuredContentJson!);
        Assert.Multiple(() =>
        {
            Assert.That(output.RootElement.GetProperty("connections").GetArrayLength(), Is.EqualTo(1));
            Assert.That(output.RootElement.GetProperty("connections")[0].GetProperty("name").GetString(), Is.EqualTo("pequena"));
            Assert.That(output.RootElement.GetProperty("truncated").GetBoolean(), Is.True);
        });
    }

    [Test]
    public async Task ListConnectionsDeniesCorruptProfileCollectionWithoutReturningPartialOutput()
    {
        var invalidProfiles = new ConnectionProfile?[]
        {
            null,
            Connection("nome-nulo") with { Name = null! },
            Connection("nome-invalido") with { Name = "nome\uD800" },
            Connection("id-vazio") with { Id = Guid.Empty },
            Connection("generation-ausente") with { SourceGenerationId = null },
            Connection("generation-vazia") with { SourceGenerationId = Guid.Empty }
        };

        foreach (var invalidProfile in invalidProfiles)
        {
            var provider = new SequencePolicyProvider(Policy(15));
            var profiles = new StubProfileRepository([Connection("válida"), invalidProfile!]);
            var registry = Registry(profiles, provider, new AgentPermissionEvaluator(provider));

            var result = await registry.InvokeAsync(Principal(15), Context(), LocalDestination, Metadata, AgentToolRegistry.ListConnectionsToolName, "{}");

            Assert.That(result.ErrorCode, Is.EqualTo("PermissionDenied"), $"Perfil inválido: {invalidProfile?.Name ?? "null"}");
            Assert.That(result.StructuredContentJson, Is.Null, "dados parciais não podem escapar");
        }

        var nullListProvider = new SequencePolicyProvider(Policy(15));
        var nullListRegistry = Registry(new StubProfileRepository(returnNull: true), nullListProvider, new AgentPermissionEvaluator(nullListProvider));
        var nullListResult = await nullListRegistry.InvokeAsync(Principal(15), Context(), LocalDestination, Metadata, AgentToolRegistry.ListConnectionsToolName, "{}");
        Assert.That(nullListResult.ErrorCode, Is.EqualTo("PermissionDenied"));
        Assert.That(nullListResult.StructuredContentJson, Is.Null);
    }

    [Test]
    public async Task ListConnectionsEnforcesDeadlineOnPolicyAndProfileReads()
    {
        var policyTimeoutRegistry = Registry(
            new StubProfileRepository([Connection("nao-enumerada")]),
            new BlockingPolicyProvider(),
            new AgentPermissionEvaluator(new BlockingPolicyProvider()),
            TimeSpan.FromMilliseconds(20));
        var policyTimeout = await policyTimeoutRegistry.InvokeAsync(Principal(16), Context(), LocalDestination, Metadata, AgentToolRegistry.ListConnectionsToolName, "{}");

        var profileRepository = new StubProfileRepository([Connection("nao-retornada")])
        {
            GetAllHandler = async token =>
            {
                await Task.Delay(Timeout.InfiniteTimeSpan, token);
                return Array.Empty<ConnectionProfile>();
            }
        };
        var policy = Policy(17);
        var profileProvider = new SequencePolicyProvider(policy);
        var profileTimeoutRegistry = Registry(profileRepository, profileProvider, new AgentPermissionEvaluator(profileProvider), TimeSpan.FromMilliseconds(20));
        var profileTimeout = await profileTimeoutRegistry.InvokeAsync(Principal(17), Context(), LocalDestination, Metadata, AgentToolRegistry.ListConnectionsToolName, "{}");

        Assert.Multiple(() =>
        {
            Assert.That(policyTimeout.ErrorCode, Is.EqualTo("DeadlineExceeded"));
            Assert.That(profileTimeout.ErrorCode, Is.EqualTo("DeadlineExceeded"));
            Assert.That(policyTimeout.StructuredContentJson, Is.Null);
            Assert.That(profileTimeout.StructuredContentJson, Is.Null);
        });
    }

    [Test]
    public async Task ListConnectionsDeadlineReturnsWhenRepositoryIgnoresCancellationAndObservesLateFault()
    {
        var lateOperation = new TaskCompletionSource<IReadOnlyList<ConnectionProfile>>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var profiles = new StubProfileRepository([Connection("nao-retornada")])
        {
            GetAllHandler = _ => lateOperation.Task
        };
        var policy = Policy(20);
        var provider = new SequencePolicyProvider(policy);
        var registry = Registry(profiles, provider, new AgentPermissionEvaluator(provider), TimeSpan.FromMilliseconds(30));

        var result = await registry.InvokeAsync(Principal(20), Context(), LocalDestination, Metadata,
            AgentToolRegistry.ListConnectionsToolName, "{}").WaitAsync(TimeSpan.FromSeconds(2));
        lateOperation.TrySetException(new InvalidOperationException("falha tardia não deve escapar"));

        Assert.Multiple(() =>
        {
            Assert.That(result.ErrorCode, Is.EqualTo("DeadlineExceeded"));
            Assert.That(result.StructuredContentJson, Is.Null);
            Assert.That(profiles.GetAllCalls, Is.EqualTo(1));
        });
    }

    [Test]
    public async Task CallerCancellationRemainsCancellationWhenRepositoryIgnoresToken()
    {
        var lateOperation = new TaskCompletionSource<IReadOnlyList<ConnectionProfile>>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var profiles = new StubProfileRepository([Connection("nao-retornada")])
        {
            GetAllHandler = _ => lateOperation.Task
        };
        var policy = Policy(21);
        var provider = new SequencePolicyProvider(policy);
        var registry = Registry(profiles, provider, new AgentPermissionEvaluator(provider), TimeSpan.FromSeconds(1));
        using var cancellation = new CancellationTokenSource(TimeSpan.FromMilliseconds(30));

        var invocation = registry.InvokeAsync(Principal(21), Context(), LocalDestination, Metadata,
            AgentToolRegistry.ListConnectionsToolName, "{}", cancellation.Token);
        Assert.CatchAsync<OperationCanceledException>(async () =>
            await invocation.WaitAsync(TimeSpan.FromSeconds(2)));
        lateOperation.TrySetException(new InvalidOperationException("falha tardia não deve escapar"));
    }

    [Test]
    public async Task ListConnectionsRevalidatesPolicyRevisionBeforeReturningOutput()
    {
        var profile = Connection("permitida");
        var provider = new SequencePolicyProvider(Policy(10, Grant(profile)), Policy(10, Grant(profile)), Policy(11));
        var registry = Registry(new StubProfileRepository([profile]), provider, new AgentPermissionEvaluator(provider));

        var result = await registry.InvokeAsync(Principal(10), Context(), LocalDestination, Metadata, AgentToolRegistry.ListConnectionsToolName, "{}");

        Assert.That(result.ErrorCode, Is.EqualTo("PermissionDenied"));
        Assert.That(result.StructuredContentJson, Is.Null);
    }

    [Test]
    public async Task ListConnectionsHonorsCancellationBeforeProfileAccess()
    {
        var profiles = new StubProfileRepository([Connection("local")]);
        var policy = Policy(12, Grant(profiles.Profiles[0]));
        var provider = new SequencePolicyProvider(policy);
        var registry = Registry(profiles, provider, new AgentPermissionEvaluator(provider));
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        Assert.ThrowsAsync<OperationCanceledException>(() => registry.InvokeAsync(
            Principal(12), Context(), LocalDestination, Metadata, AgentToolRegistry.ListConnectionsToolName, "{}", cancellation.Token));
        Assert.That(profiles.GetAllCalls, Is.Zero);
    }

    [TestCase("generation")]
    [TestCase("name")]
    [TestCase("readOnly")]
    [TestCase("id")]
    [TestCase("removed")]
    [TestCase("duplicate")]
    [TestCase("invalidName")]
    [TestCase("missingGeneration")]
    [TestCase("nullProfile")]
    [TestCase("nullCollection")]
    public async Task ListConnectionsDeniesChangedProjectedProfilesBeforeReturningOutput(string change)
    {
        var profile = Connection("permitida");
        IReadOnlyList<ConnectionProfile> final = change switch
        {
            "generation" => [profile with { SourceGenerationId = Guid.NewGuid() }],
            "name" => [profile with { Name = "renomeada" }],
            "readOnly" => [profile with { IsReadOnly = !profile.IsReadOnly }],
            "id" => [profile with { Id = Guid.NewGuid() }],
            "removed" => [],
            "duplicate" => [profile, profile],
            "invalidName" => [profile with { Name = "inválido\uD800" }],
            "missingGeneration" => [profile with { SourceGenerationId = null }],
            "nullProfile" => [null!],
            "nullCollection" => null!,
            _ => throw new ArgumentOutOfRangeException(nameof(change))
        };
        var profiles = new SequenceProfileRepository([profile], final);
        var provider = new SequencePolicyProvider(Policy(22, Grant(profile)));
        var registry = Registry(profiles, provider, new AgentPermissionEvaluator(provider));

        var result = await registry.InvokeAsync(Principal(22), Context(), LocalDestination, Metadata,
            AgentToolRegistry.ListConnectionsToolName, "{}");

        Assert.Multiple(() =>
        {
            Assert.That(result.ErrorCode, Is.EqualTo(change == "nullCollection" ? "ExecutionFailed" : "PermissionDenied"));
            Assert.That(result.StructuredContentJson, Is.Null);
            Assert.That(profiles.GetAllCalls, Is.EqualTo(2));
        });
    }

    [Test]
    public async Task ListConnectionsAcceptsUnchangedProjectionWhenFinalOrderOrUnexposedFieldsChange()
    {
        var first = Connection("primeira");
        var second = Connection("segunda");
        var profiles = new SequenceProfileRepository([first, second],
            [second with { Tags = "não expor" }, first with { IsFavorite = true }]);
        var provider = new SequencePolicyProvider(Policy(23, Grant(first), Grant(second)));
        var registry = Registry(profiles, provider, new AgentPermissionEvaluator(provider));

        var result = await registry.InvokeAsync(Principal(23), Context(), LocalDestination, Metadata,
            AgentToolRegistry.ListConnectionsToolName, "{}");

        Assert.That(result.Succeeded, Is.True);
        using var json = JsonDocument.Parse(result.StructuredContentJson!);
        var connections = json.RootElement.GetProperty("connections");
        Assert.That(connections.GetArrayLength(), Is.EqualTo(2));
        Assert.That(connections[0].GetProperty("name").GetString(), Is.EqualTo(first.Name));
        Assert.That(connections[1].GetProperty("name").GetString(), Is.EqualTo(second.Name));
        Assert.That(result.StructuredContentJson, Does.Not.Contain("não expor"));
        Assert.That(profiles.GetAllCalls, Is.EqualTo(4));
    }

    [Test]
    public async Task FinalProfileReadFailureDoesNotExposeRepositoryError()
    {
        var profile = Connection("permitida");
        var profiles = new SequenceProfileRepository([profile], [profile])
        {
            FinalReadHandler = _ => throw new InvalidOperationException("mongodb://private:secret@host")
        };
        var provider = new SequencePolicyProvider(Policy(24, Grant(profile)));
        var registry = Registry(profiles, provider, new AgentPermissionEvaluator(provider));

        var result = await registry.InvokeAsync(Principal(24), Context(), LocalDestination, Metadata,
            AgentToolRegistry.ListConnectionsToolName, "{}");

        Assert.That(result.ErrorCode, Is.EqualTo("ExecutionFailed"));
        Assert.That(result.StructuredContentJson, Is.Null);
    }

    [Test]
    public async Task FinalProfileReadHonorsDeadlineWhenRepositoryIgnoresCancellation()
    {
        var profile = Connection("permitida");
        var lateRead = new TaskCompletionSource<IReadOnlyList<ConnectionProfile>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var profiles = new SequenceProfileRepository([profile], [profile]) { FinalReadHandler = _ => lateRead.Task };
        var provider = new SequencePolicyProvider(Policy(25, Grant(profile)));
        var registry = Registry(profiles, provider, new AgentPermissionEvaluator(provider), TimeSpan.FromMilliseconds(30));

        var result = await registry.InvokeAsync(Principal(25), Context(), LocalDestination, Metadata,
            AgentToolRegistry.ListConnectionsToolName, "{}").WaitAsync(TimeSpan.FromSeconds(2));
        lateRead.TrySetException(new InvalidOperationException("falha tardia privada"));

        Assert.That(result.ErrorCode, Is.EqualTo("DeadlineExceeded"));
        Assert.That(result.StructuredContentJson, Is.Null);
        Assert.That(profiles.GetAllCalls, Is.EqualTo(2));
    }

    [Test]
    public async Task FinalProfileReadHonorsCallerCancellationWhenRepositoryIgnoresToken()
    {
        var profile = Connection("permitida");
        var enteredFinalRead = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var lateRead = new TaskCompletionSource<IReadOnlyList<ConnectionProfile>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var profiles = new SequenceProfileRepository([profile], [profile])
        {
            FinalReadHandler = _ => { enteredFinalRead.SetResult(); return lateRead.Task; }
        };
        var provider = new SequencePolicyProvider(Policy(26, Grant(profile)));
        var registry = Registry(profiles, provider, new AgentPermissionEvaluator(provider));
        using var cancellation = new CancellationTokenSource();

        var invocation = registry.InvokeAsync(Principal(26), Context(), LocalDestination, Metadata,
            AgentToolRegistry.ListConnectionsToolName, "{}", cancellation.Token);
        await enteredFinalRead.Task.WaitAsync(TimeSpan.FromSeconds(2));
        cancellation.Cancel();
        Assert.CatchAsync<OperationCanceledException>(async () => await invocation.WaitAsync(TimeSpan.FromSeconds(2)));
        lateRead.TrySetException(new InvalidOperationException("falha tardia privada"));
    }

    [Test]
    public async Task ListConnectionsRequiresInvocationAndExplicitOutputScopeBeforeProfileEnumeration()
    {
        var profiles = new StubProfileRepository([]);
        var policy = Policy(18);
        var provider = new SequencePolicyProvider(policy);
        var registry = Registry(profiles, provider, new AgentPermissionEvaluator(provider));

        var noContext = await registry.InvokeAsync(Principal(18), null, LocalDestination, Metadata, AgentToolRegistry.ListConnectionsToolName, "{}");
        var noDestination = await registry.InvokeAsync(Principal(18), Context(), null, Metadata, AgentToolRegistry.ListConnectionsToolName, "{}");
        var noScope = await registry.InvokeAsync(Principal(18), Context(), LocalDestination, null, AgentToolRegistry.ListConnectionsToolName, "{}");
        var wrongScope = await registry.InvokeAsync(Principal(18), Context(), LocalDestination, AgentOutputDataScope.DocumentValues, AgentToolRegistry.ListConnectionsToolName, "{}");

        Assert.Multiple(() =>
        {
            Assert.That(noContext.ErrorCode, Is.EqualTo("PermissionDenied"));
            Assert.That(noDestination.ErrorCode, Is.EqualTo("PermissionDenied"));
            Assert.That(noScope.ErrorCode, Is.EqualTo("PermissionDenied"));
            Assert.That(wrongScope.ErrorCode, Is.EqualTo("PermissionDenied"));
            Assert.That(profiles.GetAllCalls, Is.Zero);
        });
    }

    [Test]
    public async Task ExternalOutputRequiresMatchingProviderAndExactGenerationGrant()
    {
        var profile = Connection("externa");
        var externalDestination = AgentOutputDestination.ProviderExternal("provider-a");
        // Internal principal (native chat): its channel carries no MCP client ID.
        var externalContext = new AgentInvocationContext("provider-a", null, SessionId, TurnId);
        var mismatchedContext = new AgentInvocationContext("provider-b", null, SessionId, TurnId);
        var grant = new AgentPermissionGrant(PrincipalId, AgentInvocationScope.ForTurn(SessionId, TurnId), profile.SourceGenerationId!.Value,
            AgentPermission.ReadMetadata, AgentNamespaceScope.ForConnection(profile.Id), externalDestination, Metadata);
        var policy = Policy(19, grant);
        var provider = new SequencePolicyProvider(policy);
        var registry = Registry(new StubProfileRepository([profile]), provider, new AgentPermissionEvaluator(provider));

        var mismatch = await registry.InvokeAsync(Principal(19), mismatchedContext, externalDestination, Metadata, AgentToolRegistry.ListConnectionsToolName, "{}");
        var matching = await registry.InvokeAsync(Principal(19), externalContext, externalDestination, Metadata, AgentToolRegistry.ListConnectionsToolName, "{}");

        Assert.That(mismatch.ErrorCode, Is.EqualTo("PermissionDenied"));
        Assert.That(matching.Succeeded, Is.True);
    }

    [Test]
    public void ListConnectionsDescriptorPublishesClosedSchemasAndCanonicalReadMetadataGrant()
    {
        var policy = Policy(13);
        var registry = Registry(new StubProfileRepository([]), new SequencePolicyProvider(policy), new AgentPermissionEvaluator(new SequencePolicyProvider(policy)));
        var descriptor = registry.FindDescriptor(AgentToolRegistry.ListConnectionsToolName)!;

        Assert.Multiple(() =>
        {
            Assert.That(descriptor.Risk, Is.EqualTo(AgentToolRisk.ReadOnly));
            Assert.That(descriptor.RequiredPermissions, Is.EqualTo(new[] { AgentPermission.ReadMetadata }));
            Assert.That(registry.GetInputSchemaJson(descriptor.Name), Does.Contain("\"additionalProperties\":false"));
            Assert.That(registry.GetOutputSchemaJson(descriptor.Name), Does.Contain("\"additionalProperties\":false"));
        });
    }

    [TestCase("mongodb://user:uri-password-canary@private-host:27017", "uri-password-canary")]
    [TestCase("sk-proj-token-canary-0123456789abcdefghijklmnopqrstuv", "token-canary")]
    [TestCase("arbitrary-secret-canary-7F41B9", "arbitrary-secret-canary")]
    [TestCase("Produção", "Produção")]
    public async Task ExternalConnectionNamesAlwaysUseAliasesWhileLocalNamesRemainUnchanged(string name, string canary)
    {
        var profile = Connection(name);
        var externalDestination = AgentOutputDestination.ProviderExternal("provider-a");
        var externalContext = new AgentInvocationContext("provider-a", null, SessionId, TurnId);
        var externalGrant = new AgentPermissionGrant(PrincipalId, AgentInvocationScope.ForTurn(SessionId, TurnId),
            profile.SourceGenerationId!.Value, AgentPermission.ReadMetadata, AgentNamespaceScope.ForConnection(profile.Id),
            externalDestination, Metadata);
        var provider = new SequencePolicyProvider(Policy(27, Grant(profile), externalGrant));
        var registry = Registry(new StubProfileRepository([profile]), provider, new AgentPermissionEvaluator(provider));

        var external = await registry.InvokeAsync(Principal(27), externalContext, externalDestination, Metadata,
            AgentToolRegistry.ListConnectionsToolName, "{}");
        var local = await registry.InvokeAsync(Principal(27), Context(), LocalDestination, Metadata,
            AgentToolRegistry.ListConnectionsToolName, "{}");

        Assert.That(external.Succeeded, Is.True);
        Assert.That(local.Succeeded, Is.True);
        using var externalJson = JsonDocument.Parse(external.StructuredContentJson!);
        using var localJson = JsonDocument.Parse(local.StructuredContentJson!);
        Assert.Multiple(() =>
        {
            Assert.That(externalJson.RootElement.GetProperty("connections")[0].GetProperty("name").GetString(),
                Is.EqualTo($"Conexão {profile.Id:D}"));
            Assert.That(external.StructuredContentJson, Does.Not.Contain(canary));
            Assert.That(localJson.RootElement.GetProperty("connections")[0].GetProperty("name").GetString(), Is.EqualTo(name));
            Assert.That(Encoding.UTF8.GetByteCount(external.StructuredContentJson!), Is.LessThanOrEqualTo(256 * 1024));
        });
    }

    [Test]
    public async Task ExternalAliasStillRevalidatesOriginalNameBeforeReturningOutput()
    {
        var profile = Connection("nome original");
        var externalDestination = AgentOutputDestination.ProviderExternal("provider-a");
        var externalContext = new AgentInvocationContext("provider-a", null, SessionId, TurnId);
        var externalGrant = new AgentPermissionGrant(PrincipalId, AgentInvocationScope.ForTurn(SessionId, TurnId),
            profile.SourceGenerationId!.Value, AgentPermission.ReadMetadata, AgentNamespaceScope.ForConnection(profile.Id),
            externalDestination, Metadata);
        var provider = new SequencePolicyProvider(Policy(28, externalGrant));
        var profiles = new SequenceProfileRepository([profile], [profile with { Name = "nome alterado" }]);
        var registry = Registry(profiles, provider, new AgentPermissionEvaluator(provider));

        var result = await registry.InvokeAsync(Principal(28), externalContext, externalDestination, Metadata,
            AgentToolRegistry.ListConnectionsToolName, "{}");

        Assert.That(result.ErrorCode, Is.EqualTo("PermissionDenied"));
        Assert.That(result.StructuredContentJson, Is.Null);
        Assert.That(profiles.GetAllCalls, Is.EqualTo(2));
    }

    [Test]
    public async Task AuditIntentFailureBlocksPolicyAndProfileAccess()
    {
        var profiles = new StubProfileRepository([Connection("restrita")]);
        var provider = new CountingPolicyProvider(Policy(31));
        var audit = new RecordingAuditRepository
        {
            AppendHandler = (_, _) => throw new IOException("segredo de armazenamento")
        };
        var registry = Registry(profiles, provider, new AgentPermissionEvaluator(provider), audit: audit);

        var result = await registry.InvokeAsync(Principal(31), Context(), LocalDestination, Metadata,
            AgentToolRegistry.ListConnectionsToolName, "{}");

        Assert.Multiple(() =>
        {
            Assert.That(result.ErrorCode, Is.EqualTo("PermissionDenied"));
            Assert.That(result.StructuredContentJson, Is.Null);
            Assert.That(provider.LoadCalls, Is.Zero);
            Assert.That(profiles.GetAllCalls, Is.Zero);
            Assert.That(audit.Events, Is.Empty);
        });
    }

    [Test]
    public async Task AuditTerminalFailureSuppressesSuccessfulOutput()
    {
        var profile = Connection("permitida");
        var provider = new SequencePolicyProvider(Policy(32, Grant(profile)));
        var audit = new RecordingAuditRepository
        {
            AppendHandler = (entry, _) => entry.Outcome == AgentAuditOutcome.Intent
                ? Task.CompletedTask : throw new IOException("segredo de armazenamento")
        };
        var registry = Registry(new StubProfileRepository([profile]), provider,
            new AgentPermissionEvaluator(provider), audit: audit);

        var result = await registry.InvokeAsync(Principal(32), Context(), LocalDestination, Metadata,
            AgentToolRegistry.ListConnectionsToolName, "{}");

        Assert.That(result.ErrorCode, Is.EqualTo("PermissionDenied"));
        Assert.That(result.StructuredContentJson, Is.Null);
        Assert.That(audit.Events.Select(item => item.Outcome), Is.EqualTo(new[] { AgentAuditOutcome.Intent }));
    }

    [Test]
    public async Task RevocationDuringSuccessAuditSuppressesAlreadyReadOutput()
    {
        var profile = Connection("nome privado canary");
        var provider = new AgentToolRegistryTestMutablePolicyProvider(Policy(32, Grant(profile)));
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var audit = new RecordingAuditRepository
        {
            AppendHandler = async (entry, _) =>
            {
                if (entry.Outcome != AgentAuditOutcome.Succeeded) return;
                entered.TrySetResult();
                await release.Task;
            }
        };
        var registry = Registry(new StubProfileRepository([profile]), provider,
            new AgentPermissionEvaluator(provider), audit: audit);

        var pending = registry.InvokeAsync(Principal(32), Context(), LocalDestination, Metadata,
            AgentToolRegistry.ListConnectionsToolName, "{}");
        await entered.Task.WaitAsync(TimeSpan.FromSeconds(2));
        provider.Current = Policy(33);
        release.TrySetResult();
        var result = await pending.WaitAsync(TimeSpan.FromSeconds(2));

        Assert.Multiple(() =>
        {
            Assert.That(result.ErrorCode, Is.EqualTo("PermissionDenied"));
            Assert.That(result.StructuredContentJson, Is.Null);
            Assert.That(audit.Events.Select(item => item.Outcome),
                Is.EqualTo(new[] { AgentAuditOutcome.Intent, AgentAuditOutcome.Succeeded, AgentAuditOutcome.Denied }));
            Assert.That(audit.Events[^1].DecisionReason,
                Is.EqualTo(AgentAuditDecisionReason.PolicyRevisionMismatch));
            Assert.That(audit.Events[^1].OutputBytes, Is.Zero);
        });
    }

    [Test]
    public async Task CancellationDuringSuccessAuditSuppressesAlreadyReadOutput()
    {
        var profile = Connection("permitida");
        var provider = new AgentToolRegistryTestMutablePolicyProvider(Policy(32, Grant(profile)));
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var audit = new RecordingAuditRepository
        {
            AppendHandler = async (entry, _) =>
            {
                if (entry.Outcome != AgentAuditOutcome.Succeeded) return;
                entered.TrySetResult();
                await release.Task;
            }
        };
        var registry = Registry(new StubProfileRepository([profile]), provider,
            new AgentPermissionEvaluator(provider), audit: audit);
        using var cancellation = new CancellationTokenSource();

        var pending = registry.InvokeAsync(Principal(32), Context(), LocalDestination, Metadata,
            AgentToolRegistry.ListConnectionsToolName, "{}", cancellation.Token);
        await entered.Task.WaitAsync(TimeSpan.FromSeconds(2));
        cancellation.Cancel();
        release.TrySetResult();
        Assert.CatchAsync<OperationCanceledException>(async () => await pending.WaitAsync(TimeSpan.FromSeconds(2)));
        Assert.That(audit.Events.Select(item => item.Outcome),
            Is.EqualTo(new[] { AgentAuditOutcome.Intent, AgentAuditOutcome.Succeeded, AgentAuditOutcome.Cancelled }));
        Assert.That(audit.Events[^1].OutputBytes, Is.Zero);
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task AuditCorrelatesIntentWithSuccessOrDenial(bool allowed)
    {
        var profile = Connection("nome privado canary");
        var provider = new SequencePolicyProvider(allowed ? Policy(33, Grant(profile)) : null);
        var audit = new RecordingAuditRepository();
        var registry = Registry(new StubProfileRepository([profile]), provider,
            new AgentPermissionEvaluator(provider), audit: audit);

        var result = await registry.InvokeAsync(Principal(33), Context(), LocalDestination, Metadata,
            AgentToolRegistry.ListConnectionsToolName, "{}");

        Assert.That(result.Succeeded, Is.EqualTo(allowed));
        Assert.That(audit.Events, Has.Count.EqualTo(2));
        var intent = audit.Events[0];
        var terminal = audit.Events[1];
        Assert.Multiple(() =>
        {
            Assert.That(intent.Outcome, Is.EqualTo(AgentAuditOutcome.Intent));
            Assert.That(intent.DecisionReason, Is.EqualTo(AgentAuditDecisionReason.NotEvaluated));
            Assert.That(terminal.InvocationId, Is.EqualTo(intent.InvocationId));
            Assert.That(terminal.PrincipalId, Is.EqualTo(intent.PrincipalId));
            Assert.That(terminal.StartedAtUtc, Is.EqualTo(intent.StartedAtUtc));
            Assert.That(terminal.Outcome, Is.EqualTo(allowed ? AgentAuditOutcome.Succeeded : AgentAuditOutcome.Denied));
            Assert.That(terminal.ItemCount, Is.EqualTo(allowed ? 1 : 0));
            Assert.That(terminal.OutputBytes, Is.EqualTo(allowed ? Encoding.UTF8.GetByteCount(result.StructuredContentJson!) : 0));
            Assert.That(string.Join(" ", audit.Events.Select(item => item.ToString())), Does.Not.Contain("nome privado canary"));
        });
    }

    [Test]
    public async Task AuditKeepsTypedCauseAndSeparatesExecutionFailureFromPermissionDenial()
    {
        var original = Connection("permitida");
        var changed = original with { SourceGenerationId = Guid.NewGuid() };
        var scenarios = new (string Name, IConnectionProfileRepository Profiles,
            IAgentAuthorizationPolicyProvider Policies, long Revision,
            AgentAuditDecisionReason Reason, AgentAuditOutcome Outcome)[]
        {
            ("missing policy", new StubProfileRepository([original]),
                new SequencePolicyProvider((AgentAuthorizationPolicySnapshot?)null), 40,
                AgentAuditDecisionReason.PolicyMissing, AgentAuditOutcome.Denied),
            ("policy read failure", new StubProfileRepository([original]),
                new SequencePolicyProvider(throws: true), 40,
                AgentAuditDecisionReason.PolicyUnavailable, AgentAuditOutcome.Denied),
            ("policy revision changed", new StubProfileRepository([original]),
                new SequencePolicyProvider(Policy(41, Grant(original))), 40,
                AgentAuditDecisionReason.PolicyRevisionMismatch, AgentAuditOutcome.Denied),
            ("permission/source generation missing", new StubProfileRepository([changed]),
                new SequencePolicyProvider(Policy(40, Grant(original))), 40,
                AgentAuditDecisionReason.PermissionMissing, AgentAuditOutcome.Denied),
            ("profile repository failed", new StubProfileRepository([])
                { GetAllHandler = _ => throw new IOException("private profile store detail") },
                new SequencePolicyProvider(Policy(40, Grant(original))), 40,
                AgentAuditDecisionReason.ExecutionFailed, AgentAuditOutcome.Failed),
            ("profile final read failed", new SequenceProfileRepository([original], [original])
                { FinalReadHandler = _ => throw new IOException("private final read detail") },
                new SequencePolicyProvider(Policy(40, Grant(original))), 40,
                AgentAuditDecisionReason.ExecutionFailed, AgentAuditOutcome.Failed)
        };

        foreach (var scenario in scenarios)
        {
            var audit = new RecordingAuditRepository();
            var registry = Registry(scenario.Profiles, scenario.Policies,
                new AgentPermissionEvaluator(scenario.Policies), audit: audit);
            var result = await registry.InvokeAsync(Principal(scenario.Revision), Context(),
                LocalDestination, Metadata, AgentToolRegistry.ListConnectionsToolName, "{}");
            Assert.Multiple(() =>
            {
                Assert.That(result.ErrorCode, Is.EqualTo(scenario.Reason == AgentAuditDecisionReason.ExecutionFailed ? "ExecutionFailed" : "PermissionDenied"), scenario.Name);
                Assert.That(result.StructuredContentJson, Is.Null, scenario.Name);
                Assert.That(audit.Events, Has.Count.EqualTo(2), scenario.Name);
                Assert.That(audit.Events[^1].DecisionReason, Is.EqualTo(scenario.Reason), scenario.Name);
                Assert.That(audit.Events[^1].Outcome, Is.EqualTo(scenario.Outcome), scenario.Name);
            });
        }
    }

    [Test]
    public async Task AuditRecordsCallerCancellationAfterIntent()
    {
        var enteredPolicy = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var provider = new GatePolicyProvider(enteredPolicy);
        var audit = new RecordingAuditRepository();
        var registry = Registry(new StubProfileRepository([]), provider,
            new AgentPermissionEvaluator(provider), audit: audit);
        using var cancellation = new CancellationTokenSource();

        var invocation = registry.InvokeAsync(Principal(34), Context(), LocalDestination, Metadata,
            AgentToolRegistry.ListConnectionsToolName, "{}", cancellation.Token);
        await enteredPolicy.Task.WaitAsync(TimeSpan.FromSeconds(2));
        cancellation.Cancel();

        Assert.CatchAsync<OperationCanceledException>(async () => await invocation);
        Assert.That(audit.Events.Select(item => item.Outcome),
            Is.EqualTo(CancelledAuditOutcomes));
    }

    [Test]
    public async Task AuditRecordsDeadlineAfterIntent()
    {
        var provider = new BlockingPolicyProvider();
        var audit = new RecordingAuditRepository();
        var registry = Registry(new StubProfileRepository([]), provider,
            new AgentPermissionEvaluator(provider), TimeSpan.FromMilliseconds(20), audit);

        var result = await registry.InvokeAsync(Principal(35), Context(), LocalDestination, Metadata,
            AgentToolRegistry.ListConnectionsToolName, "{}");

        Assert.That(result.ErrorCode, Is.EqualTo("DeadlineExceeded"));
        Assert.That(audit.Events.Select(item => item.Outcome),
            Is.EqualTo(CancelledAuditOutcomes));
    }

    [Test]
    public async Task ExternalAuditUsesValidatedTechnicalProviderIdentifier()
    {
        var profile = Connection("segredo livre canary");
        var destination = AgentOutputDestination.ProviderExternal("provider-a");
        var context = new AgentInvocationContext("provider-a", null, SessionId, TurnId);
        var grant = new AgentPermissionGrant(PrincipalId, AgentInvocationScope.ForTurn(SessionId, TurnId),
            profile.SourceGenerationId!.Value, AgentPermission.ReadMetadata,
            AgentNamespaceScope.ForConnection(profile.Id), destination, Metadata);
        var provider = new SequencePolicyProvider(Policy(36, grant));
        var audit = new RecordingAuditRepository();
        var registry = Registry(new StubProfileRepository([profile]), provider,
            new AgentPermissionEvaluator(provider), audit: audit);

        var result = await registry.InvokeAsync(Principal(36), context, destination, Metadata,
            AgentToolRegistry.ListConnectionsToolName, "{}");

        Assert.That(result.Succeeded, Is.True);
        Assert.That(audit.Events, Has.Count.EqualTo(2));
        Assert.That(audit.Events.All(item => item.Channel == AgentAuditChannel.ProviderExternal &&
            item.ExternalIdentifier == "provider-a"), Is.True);
        Assert.That(string.Join(" ", audit.Events), Does.Not.Contain("segredo livre canary"));
    }

    private static AgentToolRegistry Registry(
        IConnectionProfileRepository profiles,
        IAgentAuthorizationPolicyProvider policies,
        IAgentPermissionEvaluator evaluator,
        TimeSpan? timeout = null,
        IAgentAuditRepository? audit = null,
        IMongoMetadataSource? metadata = null,
        IAgentMongoFindSource? find = null,
        IAgentMongoCountSource? count = null,
        IAgentMongoDistinctSource? distinct = null,
        IAgentMongoIndexSource? indexes = null,
        IAgentMongoExplainSource? explain = null) => new(profiles, policies, evaluator, audit ?? new RecordingAuditRepository(), timeout, metadata, find: find, count: count, distinct: distinct, indexes: indexes, explain: explain,
        exposure: AllReadStages, principalAuthority: new TestAgentPrincipalAuthority());

    // Behavioral fixtures exercise the whole read catalog. Closed-by-default exposure has dedicated tests.
    private static AgentToolExposure AllReadStages => AgentToolExposure.Through(AgentToolExposureStage.DerivedReads);

    [TestCase(false)]
    [TestCase(true)]
    public async Task ListConnectionsExternalTruncationCountsOnlyAuthorizedProfilesAndNeverReadsMongo(bool authorizeExtra)
    {
        var authorized = Enumerable.Range(0, 200).Select(index => Connection("name-secret-canary-" + index) with
        {
            ConnectionString = "mongodb://account-canary:uri-secret-canary@host-canary:27017",
            TargetHost = "target-host-canary", Environment = "environment-canary"
        }).ToArray();
        var extra = Connection("extra-private-name-canary");
        var denied = Connection("denied-private-name-canary");
        var destination = AgentOutputDestination.ProviderExternal("provider-a");
        var context = new AgentInvocationContext("provider-a", null, SessionId, TurnId);
        var granted = authorizeExtra ? authorized.Append(extra) : authorized;
        var grants = granted.Select(profile => new AgentPermissionGrant(PrincipalId,
            AgentInvocationScope.ForTurn(SessionId, TurnId), profile.SourceGenerationId!.Value,
            AgentPermission.ReadMetadata, AgentNamespaceScope.ForConnection(profile.Id), destination, Metadata)).ToArray();
        var provider = new SequencePolicyProvider(Policy(9, grants));
        var metadata = new StubMetadataSource { Fail = true };
        var indexes = new StubIndexSource();
        var audit = new RecordingAuditRepository();
        var registry = Registry(new StubProfileRepository([denied, .. authorized, extra]), provider,
            new AgentPermissionEvaluator(provider), audit: audit, metadata: metadata, indexes: indexes);

        var result = await registry.InvokeAsync(Principal(9), context, destination, Metadata,
            AgentToolRegistry.ListConnectionsToolName, "{}");

        Assert.That(result.Succeeded, Is.True, result.ErrorCode);
        using var json = JsonDocument.Parse(result.StructuredContentJson!);
        var connections = json.RootElement.GetProperty("connections").EnumerateArray().ToArray();
        var publicOutput = result.StructuredContentJson + JsonSerializer.Serialize(audit.Events);
        Assert.Multiple(() =>
        {
            Assert.That(connections, Has.Length.EqualTo(200));
            Assert.That(json.RootElement.GetProperty("truncated").GetBoolean(), Is.EqualTo(authorizeExtra),
                "An inaccessible extra profile must not change the truncation bit.");
            Assert.That(connections.Select(item => item.GetProperty("id").GetGuid()),
                Is.EqualTo(authorized.Select(profile => profile.Id)));
            Assert.That(connections.Select(item => item.GetProperty("name").GetString()),
                Is.EqualTo(authorized.Select(profile => $"Conexão {profile.Id:D}")));
            Assert.That(connections.All(item => item.EnumerateObject().Select(property => property.Name)
                .Order(StringComparer.Ordinal).SequenceEqual(SummaryPropertyNames.Order(StringComparer.Ordinal))), Is.True);
            Assert.That(publicOutput, Does.Not.Contain("canary"));
            Assert.That(result.StructuredContentJson, Does.Not.Contain(denied.Id.ToString("D")));
            Assert.That(result.StructuredContentJson, Does.Not.Contain(extra.Id.ToString("D")));
            Assert.That(metadata.DatabaseCalls + metadata.CollectionCalls + metadata.BoundedDatabaseCalls +
                metadata.BoundedCollectionCalls + indexes.Calls, Is.Zero);
            Assert.That(audit.Events, Has.Count.EqualTo(2));
            Assert.That(audit.Events[1].ItemCount, Is.EqualTo(200));
            Assert.That(Encoding.UTF8.GetByteCount(result.StructuredContentJson!), Is.LessThanOrEqualTo(256 * 1024));
        });
    }

    private static AgentPermissionGrant[] FindOneDocumentGrants(ConnectionProfile profile) =>
        new[] { AgentPermission.ExecuteReadQueries, AgentPermission.ReadDocuments }
            .Select(permission => new AgentPermissionGrant(PrincipalId, AgentInvocationScope.ForTurn(SessionId, TurnId),
                profile.SourceGenerationId!.Value, permission,
                AgentNamespaceScope.ForCollection(profile.Id, "allowed", "visible"), LocalDestination,
                AgentOutputDataScope.DocumentValues)).ToArray();

    private static AgentPermissionGrant[] SampleDocumentsReadGrants(ConnectionProfile profile) =>
        new[] { AgentPermission.ExecuteReadQueries, AgentPermission.ReadDocuments }
            .Select(permission => new AgentPermissionGrant(PrincipalId, AgentInvocationScope.ForTurn(SessionId, TurnId),
                profile.SourceGenerationId!.Value, permission,
                AgentNamespaceScope.ForCollection(profile.Id, "allowed", "visible"), LocalDestination,
                AgentOutputDataScope.DocumentValues)).ToArray();

    [Test]
    public async Task MetadataNamesRequireExactNamespaceGrantAndExternalDestination()
    {
        var profile = Connection("profile canary");
        var destination = AgentOutputDestination.ProviderExternal("provider-a");
        var context = new AgentInvocationContext("provider-a", null, SessionId, TurnId);
        var grant = new AgentPermissionGrant(PrincipalId, AgentInvocationScope.ForTurn(SessionId, TurnId),
            profile.SourceGenerationId!.Value, AgentPermission.ReadMetadata,
            AgentNamespaceScope.ForDatabase(profile.Id, "allowed"), destination, Metadata);
        var provider = new SequencePolicyProvider(Policy(60, grant));
        var metadata = new StubMetadataSource { Databases = ["allowed", "hidden"] };
        var audit = new RecordingAuditRepository();
        var registry = Registry(new StubProfileRepository([profile]), provider,
            new AgentPermissionEvaluator(provider), audit: audit, metadata: metadata);

        var result = await registry.InvokeAsync(Principal(60), context, destination, Metadata,
            AgentToolRegistry.ListDatabasesToolName, $"{{\"connectionId\":\"{profile.Id:D}\"}}");

        Assert.That(result.Succeeded, Is.True);
        using var output = JsonDocument.Parse(result.StructuredContentJson!);
        Assert.That(output.RootElement.GetProperty("names").EnumerateArray().Select(x => x.GetString()),
            Is.EqualTo(AllowedDatabaseName));
        Assert.That(result.StructuredContentJson, Does.Not.Contain("hidden"));
        Assert.That(metadata.DatabaseCalls, Is.EqualTo(1));
        Assert.That(audit.Events.Select(x => x.ToolName), Is.EqualTo(DatabaseAuditToolNames));
        Assert.That(audit.Events.All(x => x.ConnectionId == profile.Id), Is.True);
    }

    [Test]
    public async Task CollectionsFilterByCollectionGrantAndKeepDatabaseOutOfAudit()
    {
        var profile = Connection("profile");
        var grant = new AgentPermissionGrant(PrincipalId, AgentInvocationScope.ForTurn(SessionId, TurnId),
            profile.SourceGenerationId!.Value, AgentPermission.ReadMetadata,
            AgentNamespaceScope.ForCollection(profile.Id, "db", "visible"), LocalDestination, Metadata);
        var provider = new SequencePolicyProvider(Policy(61, grant));
        var metadata = new StubMetadataSource { Collections = [new("visible", CollectionKind.Unknown), new("private", CollectionKind.Unknown)] };
        var audit = new RecordingAuditRepository();
        var registry = Registry(new StubProfileRepository([profile]), provider,
            new AgentPermissionEvaluator(provider), audit: audit, metadata: metadata);

        var result = await registry.InvokeAsync(Principal(61), Context(), LocalDestination, Metadata,
            AgentToolRegistry.ListCollectionsToolName, $"{{\"connectionId\":\"{profile.Id:D}\",\"database\":\"db\"}}");

        Assert.That(result.Succeeded, Is.True);
        using var output = JsonDocument.Parse(result.StructuredContentJson!);
        Assert.That(output.RootElement.GetProperty("names").EnumerateArray().Select(x => x.GetString()),
            Is.EqualTo(VisibleCollectionName));
        Assert.That(metadata.CollectionCalls, Is.EqualTo(1));
        Assert.That(audit.Events.All(x => x.NamespaceKind == AgentAuditNamespaceKind.Pseudonym &&
            x.DatabaseName is null && x.CollectionName is null), Is.True);
    }

    [Test]
    public async Task MetadataDeniesBeforeSourceWithoutUsableGrantAndRejectsExtraArguments()
    {
        var profile = Connection("profile");
        var provider = new SequencePolicyProvider(Policy(62));
        var metadata = new StubMetadataSource { Databases = ["db"] };
        var registry = Registry(new StubProfileRepository([profile]), provider,
            new AgentPermissionEvaluator(provider), metadata: metadata);
        var arguments = $"{{\"connectionId\":\"{profile.Id:D}\"}}";

        var denied = await registry.InvokeAsync(Principal(62), Context(), LocalDestination, Metadata,
            AgentToolRegistry.ListDatabasesToolName, arguments);
        var invalid = await registry.InvokeAsync(Principal(62), Context(), LocalDestination, Metadata,
            AgentToolRegistry.ListDatabasesToolName, arguments[..^1] + ",\"extra\":1}");

        Assert.That(denied.ErrorCode, Is.EqualTo("PermissionDenied"));
        Assert.That(invalid.ErrorCode, Is.EqualTo("InvalidArguments"));
        Assert.That(metadata.DatabaseCalls, Is.Zero);
    }

    [TestCase(AgentToolRegistry.ListDatabasesToolName)]
    [TestCase(AgentToolRegistry.ListCollectionsToolName)]
    public async Task MetadataRevocationDuringProfileReadDeniesBeforeSource(string toolName)
    {
        var profile = Connection("profile");
        var provider = new AgentToolRegistryTestMutablePolicyProvider(Policy(62, Grant(profile)));
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var profiles = new SequenceProfileRepository([profile], [profile])
        {
            InitialReadHandler = async token =>
            {
                entered.TrySetResult();
                await release.Task.WaitAsync(token);
                return [profile];
            }
        };
        var metadata = new StubMetadataSource
        {
            Databases = ["db"], Collections = [new("items", CollectionKind.Unknown)]
        };
        var audit = new RecordingAuditRepository();
        var registry = Registry(profiles, provider, new AgentPermissionEvaluator(provider),
            audit: audit, metadata: metadata);
        var arguments = toolName == AgentToolRegistry.ListDatabasesToolName
            ? $"{{\"connectionId\":\"{profile.Id:D}\"}}"
            : $"{{\"connectionId\":\"{profile.Id:D}\",\"database\":\"db\"}}";

        var pending = registry.InvokeAsync(Principal(62), Context(), LocalDestination, Metadata,
            toolName, arguments);
        try
        {
            await entered.Task.WaitAsync(TimeSpan.FromSeconds(2));
            provider.Current = Policy(63);
        }
        finally
        {
            release.TrySetResult();
        }
        var result = await pending;

        Assert.Multiple(() =>
        {
            Assert.That(result.ErrorCode, Is.EqualTo("PermissionDenied"));
            Assert.That(result.StructuredContentJson, Is.Null);
            Assert.That(metadata.BoundedDatabaseCalls + metadata.BoundedCollectionCalls, Is.Zero,
                "Revocation observed before dispatch must prevent enumeration, not merely suppress its output.");
            Assert.That(audit.Events, Has.Count.EqualTo(2));
            Assert.That(audit.Events[1].DecisionReason, Is.EqualTo(AgentAuditDecisionReason.PolicyRevisionMismatch));
        });
    }

    [TestCase(AgentToolRegistry.ListDatabasesToolName)]
    [TestCase(AgentToolRegistry.ListCollectionsToolName)]
    public async Task MetadataSuppressesOutputWhenProfileChangesOrSourceFails(string toolName)
    {
        var profile = Connection("profile");
        var changed = profile with { SourceGenerationId = Guid.NewGuid() };
        var grant = Grant(profile);
        var provider = new SequencePolicyProvider(Policy(63, grant));
        var metadata = new StubMetadataSource
        {
            Databases = ["db"], Collections = [new("items", CollectionKind.Unknown)]
        };
        var registry = Registry(new SequenceProfileRepository([profile], [changed]), provider,
            new AgentPermissionEvaluator(provider), metadata: metadata);
        var arguments = toolName == AgentToolRegistry.ListDatabasesToolName
            ? $"{{\"connectionId\":\"{profile.Id:D}\"}}"
            : $"{{\"connectionId\":\"{profile.Id:D}\",\"database\":\"db\"}}";

        var result = await registry.InvokeAsync(Principal(63), Context(), LocalDestination, Metadata,
            toolName, arguments);
        Assert.That(result.ErrorCode, Is.EqualTo("PermissionDenied"));
        Assert.That(result.StructuredContentJson, Is.Null);
        Assert.That(metadata.BoundedDatabaseCalls + metadata.BoundedCollectionCalls, Is.Zero);

        metadata = new StubMetadataSource { Fail = true };
        provider = new SequencePolicyProvider(Policy(63, grant));
        registry = Registry(new StubProfileRepository([profile]), provider,
            new AgentPermissionEvaluator(provider), metadata: metadata);
        result = await registry.InvokeAsync(Principal(63), Context(), LocalDestination, Metadata,
            toolName, arguments);
        Assert.That(result.ErrorCode, Is.EqualTo("ExecutionFailed"));
        Assert.That(result.StructuredContentJson, Is.Null);
    }

    [Test]
    public async Task MetadataTruncatesAfterTwoHundredAuthorizedNames()
    {
        var profile = Connection("profile");
        var provider = new SequencePolicyProvider(Policy(64, Grant(profile)));
        var metadata = new StubMetadataSource { Databases = Enumerable.Range(0, 201).Select(i => $"db{i}").ToArray() };
        var registry = Registry(new StubProfileRepository([profile]), provider,
            new AgentPermissionEvaluator(provider), metadata: metadata);
        var result = await registry.InvokeAsync(Principal(64), Context(), LocalDestination, Metadata,
            AgentToolRegistry.ListDatabasesToolName, $"{{\"connectionId\":\"{profile.Id:D}\"}}");
        Assert.That(result.Succeeded, Is.True);
        using var output = JsonDocument.Parse(result.StructuredContentJson!);
        Assert.That(output.RootElement.GetProperty("names").GetArrayLength(), Is.EqualTo(200));
        Assert.That(output.RootElement.GetProperty("truncated").GetBoolean(), Is.True);
    }

    [Test]
    public async Task MetadataDeadlineAndCallerCancellationCloseAuditWithoutOutput()
    {
        var profile = Connection("profile");
        var provider = new SequencePolicyProvider(Policy(65, Grant(profile)));
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var metadata = new StubMetadataSource
        {
            DatabaseHandler = async token =>
            {
                entered.TrySetResult();
                await Task.Delay(Timeout.InfiniteTimeSpan, token);
                return [];
            }
        };
        var audit = new RecordingAuditRepository();
        var registry = Registry(new StubProfileRepository([profile]), provider,
            new AgentPermissionEvaluator(provider), TimeSpan.FromMilliseconds(20), audit, metadata);
        var args = $"{{\"connectionId\":\"{profile.Id:D}\"}}";

        var timedOut = await registry.InvokeAsync(Principal(65), Context(), LocalDestination, Metadata,
            AgentToolRegistry.ListDatabasesToolName, args);
        Assert.That(timedOut.ErrorCode, Is.EqualTo("DeadlineExceeded"));
        Assert.That(timedOut.StructuredContentJson, Is.Null);
        Assert.That(audit.Events.Select(x => x.Outcome),
            Is.EqualTo(new[] { AgentAuditOutcome.Intent, AgentAuditOutcome.Cancelled }));

        provider = new SequencePolicyProvider(Policy(65, Grant(profile)));
        audit = new RecordingAuditRepository();
        registry = Registry(new StubProfileRepository([profile]), provider,
            new AgentPermissionEvaluator(provider), audit: audit, metadata: metadata);
        using var cancellation = new CancellationTokenSource();
        var pending = registry.InvokeAsync(Principal(65), Context(), LocalDestination, Metadata,
            AgentToolRegistry.ListDatabasesToolName, args, cancellation.Token);
        await entered.Task.WaitAsync(TimeSpan.FromSeconds(2));
        cancellation.Cancel();
        Assert.CatchAsync<OperationCanceledException>(async () => await pending);
        Assert.That(audit.Events.Select(x => x.Outcome),
            Is.EqualTo(new[] { AgentAuditOutcome.Intent, AgentAuditOutcome.Cancelled }));
    }

    [TestCase(false, false)]
    [TestCase(false, true)]
    [TestCase(true, false)]
    [TestCase(true, true)]
    public async Task DatabaseCancellationOrDeadlineSuppressesLateCompletionWithoutRetry(bool deadline, bool lateFault)
    {
        var profile = Connection("profile");
        var policies = new SequencePolicyProvider(Policy(164, Grant(profile)));
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource<IReadOnlyList<string>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var metadata = new StubMetadataSource
        {
            DatabaseHandler = _ => { entered.TrySetResult(); return release.Task; }
        };
        var audit = new RecordingAuditRepository();
        var registry = Registry(new StubProfileRepository([profile]), policies,
            new AgentPermissionEvaluator(policies), deadline ? TimeSpan.FromMilliseconds(50) : null,
            audit, metadata);
        using var cancellation = new CancellationTokenSource();
        var pending = registry.InvokeAsync(Principal(164), Context(), LocalDestination, Metadata,
            AgentToolRegistry.ListDatabasesToolName,
            $"{{\"connectionId\":\"{profile.Id:D}\"}}",
            deadline ? CancellationToken.None : cancellation.Token);

        await entered.Task.WaitAsync(TimeSpan.FromSeconds(2));
        AgentToolInvocationResult? result = null;
        if (deadline)
        {
            result = await pending;
            Assert.That(result.ErrorCode, Is.EqualTo("DeadlineExceeded"));
        }
        else
        {
            cancellation.Cancel();
            Assert.CatchAsync<OperationCanceledException>(async () => await pending);
        }

        if (lateFault) release.TrySetException(new IOException("late database source secret"));
        else release.TrySetResult(["late-database-canary"]);
        await Task.Yield();

        Assert.Multiple(() =>
        {
            Assert.That(result?.StructuredContentJson, Is.Null);
            Assert.That(metadata.BoundedDatabaseCalls, Is.EqualTo(1));
            Assert.That(audit.Events.Select(item => item.Outcome),
                Is.EqualTo(new[] { AgentAuditOutcome.Intent, AgentAuditOutcome.Cancelled }));
            Assert.That(JsonSerializer.Serialize(audit.Events), Does.Not.Contain("canary"));
            Assert.That(JsonSerializer.Serialize(audit.Events), Does.Not.Contain("secret"));
        });
    }

    [TestCase(false, false)]
    [TestCase(false, true)]
    [TestCase(true, false)]
    [TestCase(true, true)]
    public async Task CollectionCancellationOrDeadlineSuppressesLateCompletionWithoutRetry(bool deadline, bool lateFault)
    {
        var profile = Connection("profile");
        var policies = new SequencePolicyProvider(Policy(165, Grant(profile)));
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource<IReadOnlyList<CollectionEntry>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var metadata = new StubMetadataSource
        {
            CollectionHandler = _ => { entered.TrySetResult(); return release.Task; }
        };
        var audit = new RecordingAuditRepository();
        var registry = Registry(new StubProfileRepository([profile]), policies,
            new AgentPermissionEvaluator(policies), deadline ? TimeSpan.FromMilliseconds(50) : null,
            audit, metadata);
        using var cancellation = new CancellationTokenSource();
        var pending = registry.InvokeAsync(Principal(165), Context(), LocalDestination, Metadata,
            AgentToolRegistry.ListCollectionsToolName,
            $"{{\"connectionId\":\"{profile.Id:D}\",\"database\":\"db\"}}",
            deadline ? CancellationToken.None : cancellation.Token);

        await entered.Task.WaitAsync(TimeSpan.FromSeconds(2));
        AgentToolInvocationResult? result = null;
        if (deadline)
        {
            result = await pending;
            Assert.That(result.ErrorCode, Is.EqualTo("DeadlineExceeded"));
        }
        else
        {
            cancellation.Cancel();
            Assert.CatchAsync<OperationCanceledException>(async () => await pending);
        }

        if (lateFault) release.TrySetException(new IOException("late collection source secret"));
        else release.TrySetResult([new("late-collection-canary", CollectionKind.Unknown)]);
        await Task.Yield();

        Assert.Multiple(() =>
        {
            Assert.That(result?.StructuredContentJson, Is.Null);
            Assert.That(metadata.BoundedCollectionCalls, Is.EqualTo(1));
            Assert.That(audit.Events.Select(item => item.Outcome),
                Is.EqualTo(new[] { AgentAuditOutcome.Intent, AgentAuditOutcome.Cancelled }));
            Assert.That(JsonSerializer.Serialize(audit.Events), Does.Not.Contain("canary"));
            Assert.That(JsonSerializer.Serialize(audit.Events), Does.Not.Contain("secret"));
        });
    }

    [Test]
    public async Task MetadataRevokedPolicySuppressesNamesAfterSourceRead()
    {
        var profile = Connection("profile");
        var provider = new SequencePolicyProvider(Policy(66, Grant(profile)), Policy(66, Grant(profile)),
            Policy(67, Grant(profile)));
        var metadata = new StubMetadataSource { Databases = ["db"] };
        var registry = Registry(new StubProfileRepository([profile]), provider,
            new AgentPermissionEvaluator(provider), metadata: metadata);

        var result = await registry.InvokeAsync(Principal(66), Context(), LocalDestination, Metadata,
            AgentToolRegistry.ListDatabasesToolName, $"{{\"connectionId\":\"{profile.Id:D}\"}}");

        Assert.That(result.ErrorCode, Is.EqualTo("PermissionDenied"));
        Assert.That(result.StructuredContentJson, Is.Null);
        Assert.That(metadata.DatabaseCalls, Is.EqualTo(1));
    }

    [Test]
    public async Task MetadataOverflowFromBoundedSourceFailsClosed()
    {
        var profile = Connection("profile");
        var provider = new SequencePolicyProvider(Policy(68, Grant(profile)));
        var metadata = new StubMetadataSource { Databases = ["db"], Overflow = true };
        var registry = Registry(new StubProfileRepository([profile]), provider,
            new AgentPermissionEvaluator(provider), metadata: metadata);

        var result = await registry.InvokeAsync(Principal(68), Context(), LocalDestination, Metadata,
            AgentToolRegistry.ListDatabasesToolName, $"{{\"connectionId\":\"{profile.Id:D}\"}}");

        Assert.That(result.ErrorCode, Is.EqualTo("ResultTooLarge"));
        Assert.That(result.StructuredContentJson, Is.Null);
        Assert.That(metadata.BoundedDatabaseCalls, Is.EqualTo(1));
    }

    [Test]
    public async Task DatabasePaginationSortsAndSkipsOnlyAuthorizedNames()
    {
        var profile = Connection("profile");
        var allowed = Enumerable.Range(1, 201).Select(i => $"db{i:D3}").ToArray();
        var grants = allowed.Select(database => new AgentPermissionGrant(PrincipalId,
            AgentInvocationScope.ForTurn(SessionId, TurnId), profile.SourceGenerationId!.Value,
            AgentPermission.ReadMetadata, AgentNamespaceScope.ForDatabase(profile.Id, database),
            LocalDestination, Metadata)).ToArray();
        var provider = new SequencePolicyProvider(Policy(69, grants));
        var metadata = new StubMetadataSource { Databases = allowed.Reverse().Append("db000").ToArray() };
        var registry = Registry(new StubProfileRepository([profile]), provider,
            new AgentPermissionEvaluator(provider), metadata: metadata);
        var first = await registry.InvokeAsync(Principal(69), Context(), LocalDestination, Metadata,
            AgentToolRegistry.ListDatabasesToolName, $"{{\"connectionId\":\"{profile.Id:D}\"}}");
        var second = await registry.InvokeAsync(Principal(69), Context(), LocalDestination, Metadata,
            AgentToolRegistry.ListDatabasesToolName, $"{{\"connectionId\":\"{profile.Id:D}\",\"skip\":200}}");

        Assert.That(first.Succeeded && second.Succeeded, Is.True);
        using var firstJson = JsonDocument.Parse(first.StructuredContentJson!);
        using var secondJson = JsonDocument.Parse(second.StructuredContentJson!);
        var firstNames = firstJson.RootElement.GetProperty("names").EnumerateArray().Select(x => x.GetString()).ToArray();
        var secondNames = secondJson.RootElement.GetProperty("names").EnumerateArray().Select(x => x.GetString()).ToArray();
        Assert.That(firstNames, Is.EqualTo(allowed.Take(200)));
        Assert.That(secondNames, Is.EqualTo(allowed.Skip(200)));
        Assert.That(firstJson.RootElement.GetProperty("truncated").GetBoolean(), Is.True);
        Assert.That(secondJson.RootElement.GetProperty("truncated").GetBoolean(), Is.False);
        Assert.That(firstNames.Intersect(secondNames), Is.Empty);
        Assert.That(metadata.BoundedDatabaseCalls, Is.EqualTo(2));
        Assert.That(metadata.CollectionCalls + metadata.BoundedCollectionCalls, Is.Zero);
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task DatabasesAnswerEmptyCatalogOrDenyMissingConnectionWithoutEnumeratingCollections(bool profileExists)
    {
        var profile = Connection("profile");
        var policies = new SequencePolicyProvider(Policy(161, Grant(profile)));
        var metadata = new StubMetadataSource();
        var audit = new RecordingAuditRepository();
        var registry = Registry(new StubProfileRepository(profileExists ? [profile] : []), policies,
            new AgentPermissionEvaluator(policies), audit: audit, metadata: metadata);

        var result = await registry.InvokeAsync(Principal(161), Context(), LocalDestination, Metadata,
            AgentToolRegistry.ListDatabasesToolName, $"{{\"connectionId\":\"{profile.Id:D}\"}}");

        Assert.Multiple(() =>
        {
            Assert.That(result.Succeeded, Is.EqualTo(profileExists));
            Assert.That(result.ErrorCode, Is.EqualTo(profileExists ? null : "PermissionDenied"));
            Assert.That(metadata.BoundedDatabaseCalls, Is.EqualTo(profileExists ? 1 : 0));
            Assert.That(metadata.CollectionCalls + metadata.BoundedCollectionCalls, Is.Zero);
            Assert.That(audit.Events, Has.Count.EqualTo(2));
            Assert.That(audit.Events[1].ItemCount, Is.Zero);
        });
        if (profileExists)
        {
            using var json = JsonDocument.Parse(result.StructuredContentJson!);
            Assert.That(json.RootElement.GetProperty("names").GetArrayLength(), Is.Zero);
            Assert.That(json.RootElement.GetProperty("truncated").GetBoolean(), Is.False);
        }
        else Assert.That(result.StructuredContentJson, Is.Null);
    }

    [TestCase("generation", false)]
    [TestCase("connection-string", false)]
    [TestCase("policy", false)]
    [TestCase("policy", true)]
    public async Task DatabasesSuppressCatalogWhenProfileOrPolicyChangesDuringEnumeration(string change, bool emptyCatalog)
    {
        var profile = Connection("profile");
        var policies = new AgentToolRegistryTestMutablePolicyProvider(Policy(162, Grant(profile)));
        IReadOnlyList<ConnectionProfile> currentProfiles = [profile];
        var repository = new StubProfileRepository { GetAllHandler = _ => Task.FromResult(currentProfiles) };
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource<IReadOnlyList<string>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var metadata = new StubMetadataSource
        {
            DatabaseHandler = _ => { entered.TrySetResult(); return release.Task; }
        };
        var audit = new RecordingAuditRepository();
        var registry = Registry(repository, policies, new AgentPermissionEvaluator(policies), audit: audit, metadata: metadata);
        var pending = registry.InvokeAsync(Principal(162), Context(), LocalDestination, Metadata,
            AgentToolRegistry.ListDatabasesToolName, $"{{\"connectionId\":\"{profile.Id:D}\"}}");
        try
        {
            await entered.Task.WaitAsync(TimeSpan.FromSeconds(2));
            if (change == "policy") policies.Current = Policy(163);
            else currentProfiles = [change == "generation"
                ? profile with { SourceGenerationId = Guid.NewGuid() }
                : profile with { ConnectionString = "mongodb://changed-database-profile-canary:27018" }];
        }
        finally
        {
            release.TrySetResult(emptyCatalog ? [] : ["late-database-canary"]);
        }
        var result = await pending;

        Assert.Multiple(() =>
        {
            Assert.That(result.ErrorCode, Is.EqualTo("PermissionDenied"));
            Assert.That(result.StructuredContentJson, Is.Null);
            Assert.That(metadata.BoundedDatabaseCalls, Is.EqualTo(1));
            Assert.That(metadata.CollectionCalls + metadata.BoundedCollectionCalls, Is.Zero);
            Assert.That(audit.Events, Has.Count.EqualTo(2));
            Assert.That(audit.Events[1].DecisionReason, Is.EqualTo(change == "policy"
                ? AgentAuditDecisionReason.PolicyRevisionMismatch : AgentAuditDecisionReason.ValidationRejected));
            Assert.That(audit.Events[1].ItemCount, Is.Zero);
            Assert.That(audit.Events[1].OutputBytes, Is.Zero);
            Assert.That(JsonSerializer.Serialize(audit.Events), Does.Not.Contain("canary"));
        });
    }

    [Test]
    public async Task CollectionPaginationReturnsSecondPageWithoutRepeatingNames()
    {
        var profile = Connection("profile");
        var names = Enumerable.Range(0, 201).Select(i => $"coll{i:D3}").ToArray();
        var provider = new SequencePolicyProvider(Policy(70, Grant(profile)));
        var metadata = new StubMetadataSource
        {
            Collections = names.Reverse().Select(item => new CollectionEntry(item, CollectionKind.Unknown)).ToArray()
        };
        var registry = Registry(new StubProfileRepository([profile]), provider,
            new AgentPermissionEvaluator(provider), metadata: metadata);
        var first = await registry.InvokeAsync(Principal(70), Context(), LocalDestination, Metadata,
            AgentToolRegistry.ListCollectionsToolName,
            $"{{\"connectionId\":\"{profile.Id:D}\",\"database\":\"db\"}}");
        var second = await registry.InvokeAsync(Principal(70), Context(), LocalDestination, Metadata,
            AgentToolRegistry.ListCollectionsToolName,
            $"{{\"connectionId\":\"{profile.Id:D}\",\"database\":\"db\",\"skip\":200}}");

        Assert.That(first.Succeeded && second.Succeeded, Is.True);
        using var firstJson = JsonDocument.Parse(first.StructuredContentJson!);
        using var secondJson = JsonDocument.Parse(second.StructuredContentJson!);
        Assert.That(firstJson.RootElement.GetProperty("names").EnumerateArray().Select(x => x.GetString()),
            Is.EqualTo(names.Take(200)));
        Assert.That(secondJson.RootElement.GetProperty("names").EnumerateArray().Select(x => x.GetString()),
            Is.EqualTo(names.Skip(200)));
        Assert.That(firstJson.RootElement.GetProperty("truncated").GetBoolean(), Is.True);
        Assert.That(secondJson.RootElement.GetProperty("truncated").GetBoolean(), Is.False);
    }

    [TestCase("empty-db", true, null)]
    [TestCase("", true, "InvalidArguments")]
    [TestCase("../outside", true, "InvalidArguments")]
    [TestCase("db\n", true, "InvalidArguments")]
    [TestCase("empty-db", false, "PermissionDenied")]
    public async Task CollectionsAnswerEmptyDatabaseOrRejectInvalidTargetWithoutDocumentReads(
        string database, bool profileExists, string? expectedError)
    {
        var profile = Connection("profile");
        var policies = new SequencePolicyProvider(Policy(158, Grant(profile)));
        var metadata = new StubMetadataSource();
        var documents = new StubFindSource();
        var audit = new RecordingAuditRepository();
        var registry = Registry(new StubProfileRepository(profileExists ? [profile] : []), policies,
            new AgentPermissionEvaluator(policies), audit: audit, metadata: metadata, find: documents);

        var result = await registry.InvokeAsync(Principal(158), Context(), LocalDestination, Metadata,
            AgentToolRegistry.ListCollectionsToolName,
            JsonSerializer.Serialize(new { connectionId = profile.Id, database }));

        Assert.Multiple(() =>
        {
            Assert.That(result.ErrorCode, Is.EqualTo(expectedError));
            Assert.That(result.Succeeded, Is.EqualTo(expectedError is null));
            Assert.That(metadata.BoundedCollectionCalls, Is.EqualTo(expectedError is null ? 1 : 0));
            Assert.That(metadata.DatabaseCalls + metadata.BoundedDatabaseCalls, Is.Zero);
            Assert.That(documents.Calls, Is.Zero);
            Assert.That(audit.Events, Has.Count.EqualTo(2));
            Assert.That(audit.Events[1].ItemCount, Is.Zero);
        });
        if (expectedError is null)
        {
            using var json = JsonDocument.Parse(result.StructuredContentJson!);
            Assert.That(json.RootElement.GetProperty("names").GetArrayLength(), Is.Zero);
            Assert.That(json.RootElement.GetProperty("truncated").GetBoolean(), Is.False);
        }
        else Assert.That(result.StructuredContentJson, Is.Null);
    }

    [TestCase("generation")]
    [TestCase("connection-string")]
    [TestCase("policy")]
    public async Task CollectionsSuppressNamesWhenProfileOrPolicyChangesDuringEnumeration(string change)
    {
        var profile = Connection("profile");
        var policies = new AgentToolRegistryTestMutablePolicyProvider(Policy(159, Grant(profile)));
        IReadOnlyList<ConnectionProfile> currentProfiles = [profile];
        var repository = new StubProfileRepository { GetAllHandler = _ => Task.FromResult(currentProfiles) };
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource<IReadOnlyList<CollectionEntry>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var metadata = new StubMetadataSource
        {
            CollectionHandler = _ => { entered.TrySetResult(); return release.Task; }
        };
        var documents = new StubFindSource();
        var audit = new RecordingAuditRepository();
        var registry = Registry(repository, policies, new AgentPermissionEvaluator(policies),
            audit: audit, metadata: metadata, find: documents);
        var pending = registry.InvokeAsync(Principal(159), Context(), LocalDestination, Metadata,
            AgentToolRegistry.ListCollectionsToolName,
            $"{{\"connectionId\":\"{profile.Id:D}\",\"database\":\"db\"}}");
        try
        {
            await entered.Task.WaitAsync(TimeSpan.FromSeconds(2));
            if (change == "policy") policies.Current = Policy(160);
            else currentProfiles = [change == "generation"
                ? profile with { SourceGenerationId = Guid.NewGuid() }
                : profile with { ConnectionString = "mongodb://changed-profile-canary:27018" }];
        }
        finally
        {
            release.TrySetResult([new("late-collection-canary", CollectionKind.Unknown)]);
        }
        var result = await pending;

        Assert.Multiple(() =>
        {
            Assert.That(result.ErrorCode, Is.EqualTo("PermissionDenied"));
            Assert.That(result.StructuredContentJson, Is.Null);
            Assert.That(metadata.BoundedCollectionCalls, Is.EqualTo(1));
            Assert.That(metadata.DatabaseCalls + metadata.BoundedDatabaseCalls, Is.Zero);
            Assert.That(documents.Calls, Is.Zero);
            Assert.That(audit.Events, Has.Count.EqualTo(2));
            Assert.That(audit.Events[1].DecisionReason, Is.EqualTo(change == "policy"
                ? AgentAuditDecisionReason.PolicyRevisionMismatch : AgentAuditDecisionReason.ValidationRejected));
            Assert.That(audit.Events[1].ItemCount, Is.Zero);
            Assert.That(audit.Events[1].OutputBytes, Is.Zero);
            Assert.That(JsonSerializer.Serialize(audit.Events), Does.Not.Contain("canary"));
        });
    }

    [TestCase("-1")]
    [TestCase("10001")]
    [TestCase("1.5")]
    [TestCase("\"1\"")]
    public async Task MetadataRejectsInvalidSkipWithoutReadingSource(string value)
    {
        var profile = Connection("profile");
        var provider = new SequencePolicyProvider(Policy(71, Grant(profile)));
        var metadata = new StubMetadataSource { Databases = ["db"] };
        var registry = Registry(new StubProfileRepository([profile]), provider,
            new AgentPermissionEvaluator(provider), metadata: metadata);
        var result = await registry.InvokeAsync(Principal(71), Context(), LocalDestination, Metadata,
            AgentToolRegistry.ListDatabasesToolName,
            $"{{\"connectionId\":\"{profile.Id:D}\",\"skip\":{value}}}");
        Assert.That(result.ErrorCode, Is.EqualTo("InvalidArguments"));
        Assert.That(metadata.DatabaseCalls, Is.Zero);
    }

    [Test]
    public async Task GetIndexesProjectsMetadataAndWritesDurableOutcome()
    {
        var profile = Connection("indexes");
        var grant = new AgentPermissionGrant(PrincipalId, AgentInvocationScope.ForTurn(SessionId, TurnId),
            profile.SourceGenerationId!.Value, AgentPermission.ReadMetadata,
            AgentNamespaceScope.ForCollection(profile.Id, "db", "items"), LocalDestination, Metadata);
        var provider = new SequencePolicyProvider(Policy(95, grant));
        var audit = new RecordingAuditRepository();
        var source = new StubIndexSource { Page = new([
            new AgentMongoIndexSummary("partial_1", ["a"], true, false, false)
            { KeyDirections = ["1"], TtlSeconds = 3600, PartialFilterFields = ["status"] }
        ], false, true) };
        var registry = Registry(new StubProfileRepository([profile]), provider,
            new AgentPermissionEvaluator(provider), audit: audit, indexes: source);

        var result = await registry.InvokeAsync(Principal(95), Context(), LocalDestination, Metadata,
            AgentToolRegistry.GetIndexesToolName,
            $"{{\"connectionId\":\"{profile.Id:D}\",\"database\":\"db\",\"collection\":\"items\"}}");

        Assert.That(result.Succeeded, Is.True);
        using var json = JsonDocument.Parse(result.StructuredContentJson!);
        var index = json.RootElement.GetProperty("indexes")[0];
        Assert.Multiple(() =>
        {
            Assert.That(index.EnumerateObject().Select(item => item.Name), Is.EquivalentTo(IndexSummaryPropertyNames));
            Assert.That(index.GetProperty("keyFields")[0].GetString(), Is.EqualTo("a"));
            Assert.That(index.GetProperty("keyDirections")[0].GetString(), Is.EqualTo("1"));
            Assert.That(index.GetProperty("ttlSeconds").GetInt64(), Is.EqualTo(3600));
            Assert.That(index.GetProperty("partialFilterFields")[0].GetString(), Is.EqualTo("status"));
            Assert.That(audit.Events, Has.Count.EqualTo(2));
            Assert.That(audit.Events[1].ItemCount, Is.EqualTo(1));
            Assert.That(source.Calls, Is.EqualTo(1));
            Assert.That(source.MaximumExecutionTime, Is.EqualTo(TimeSpan.FromSeconds(5)));
        });
    }

    [Test]
    public async Task GetIndexesRequiresCollectionMetadataGrantAndClosedInput()
    {
        var profile = Connection("indexes");
        var provider = new SequencePolicyProvider(Policy(96));
        var source = new StubIndexSource();
        var registry = Registry(new StubProfileRepository([profile]), provider,
            new AgentPermissionEvaluator(provider), indexes: source);
        var input = $"{{\"connectionId\":\"{profile.Id:D}\",\"database\":\"db\",\"collection\":\"items\"}}";

        var denied = await registry.InvokeAsync(Principal(96), Context(), LocalDestination, Metadata,
            AgentToolRegistry.GetIndexesToolName, input);
        var invalid = await registry.InvokeAsync(Principal(96), Context(), LocalDestination, Metadata,
            AgentToolRegistry.GetIndexesToolName, input[..^1] + ",\"approved\":true}");

        Assert.Multiple(() =>
        {
            Assert.That(denied.ErrorCode, Is.EqualTo("PermissionDenied"));
            Assert.That(invalid.ErrorCode, Is.EqualTo("InvalidArguments"));
            Assert.That(source.Calls, Is.Zero);
        });
    }

    [Test]
    public async Task GetIndexesSuppressesOutputWhenProfileChangesAfterRead()
    {
        var profile = Connection("indexes");
        var changed = profile with { Name = "changed" };
        var grant = new AgentPermissionGrant(PrincipalId, AgentInvocationScope.ForTurn(SessionId, TurnId),
            profile.SourceGenerationId!.Value, AgentPermission.ReadMetadata,
            AgentNamespaceScope.ForCollection(profile.Id, "db", "items"), LocalDestination, Metadata);
        var provider = new SequencePolicyProvider(Policy(97, grant));
        var source = new StubIndexSource { Page = new([new("_id_", ["_id"], false, false, false)], false, true) };
        var profiles = new SequenceProfileRepository([profile], [changed]);
        var registry = Registry(profiles, provider, new AgentPermissionEvaluator(provider), indexes: source);

        var result = await registry.InvokeAsync(Principal(97), Context(), LocalDestination, Metadata,
            AgentToolRegistry.GetIndexesToolName,
            $"{{\"connectionId\":\"{profile.Id:D}\",\"database\":\"db\",\"collection\":\"items\"}}");

        Assert.Multiple(() =>
        {
            Assert.That(result.ErrorCode, Is.EqualTo("PermissionDenied"));
            Assert.That(result.StructuredContentJson, Is.Null);
            Assert.That(source.Calls, Is.Zero);
        });
    }

    [TestCase(false, false)]
    [TestCase(false, true)]
    [TestCase(true, false)]
    [TestCase(true, true)]
    public async Task GetIndexesCancellationOrDeadlineSuppressesLateCompletionAndAllowsExplicitRecovery(
        bool deadline, bool lateFault)
    {
        var profile = Connection("indexes");
        var grant = new AgentPermissionGrant(PrincipalId, AgentInvocationScope.ForTurn(SessionId, TurnId),
            profile.SourceGenerationId!.Value, AgentPermission.ReadMetadata,
            AgentNamespaceScope.ForCollection(profile.Id, "db", "items"), LocalDestination, Metadata);
        var policies = new SequencePolicyProvider(Policy(110, grant));
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource<AgentMongoIndexPage>(TaskCreationOptions.RunContinuationsAsynchronously);
        var completed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var sourceTokens = new List<CancellationToken>();
        var source = new StubIndexSource
        {
            Handler = async token =>
            {
                sourceTokens.Add(token);
                if (sourceTokens.Count > 1) return new([], false, true);
                entered.TrySetResult();
                try { return await release.Task; }
                finally { completed.TrySetResult(); }
            }
        };
        var audit = new RecordingAuditRepository();
        var registry = Registry(new StubProfileRepository([profile]), policies,
            new AgentPermissionEvaluator(policies), deadline ? TimeSpan.FromMilliseconds(250) : null,
            audit, indexes: source);
        var input = $"{{\"connectionId\":\"{profile.Id:D}\",\"database\":\"db\",\"collection\":\"items\"}}";
        using var caller = new CancellationTokenSource();
        var pending = registry.InvokeAsync(Principal(110), Context(), LocalDestination, Metadata,
            AgentToolRegistry.GetIndexesToolName, input, caller.Token);

        try
        {
            await entered.Task.WaitAsync(TimeSpan.FromSeconds(2));
            if (deadline)
            {
                var result = await pending.WaitAsync(TimeSpan.FromSeconds(2));
                Assert.Multiple(() =>
                {
                    Assert.That(result.ErrorCode, Is.EqualTo("DeadlineExceeded"));
                    Assert.That(result.StructuredContentJson, Is.Null);
                    Assert.That(caller.IsCancellationRequested, Is.False);
                });
            }
            else
            {
                caller.Cancel();
                Assert.CatchAsync<OperationCanceledException>(async () =>
                    await pending.WaitAsync(TimeSpan.FromSeconds(2)));
            }
        }
        finally
        {
            if (lateFault) release.TrySetException(new IOException("late-index-source-canary"));
            else release.TrySetResult(new([
                new("late-index-source-canary", ["private-field-canary"], false, false, false)
            ], false, true));
        }
        await completed.Task.WaitAsync(TimeSpan.FromSeconds(2));

        Assert.Multiple(() =>
        {
            Assert.That(source.Calls, Is.EqualTo(1), "A terminal invocation cannot replay a late source response.");
            Assert.That(sourceTokens[0].IsCancellationRequested, Is.True);
            Assert.That(audit.Events.Select(item => item.Outcome), Is.EqualTo(CancelledAuditOutcomes));
            Assert.That(audit.Events[1].ItemCount, Is.Zero);
            Assert.That(audit.Events[1].OutputBytes, Is.Zero);
            Assert.That(JsonSerializer.Serialize(audit.Events), Does.Not.Contain("canary"));
        });

        var recovered = await registry.InvokeAsync(Principal(110), Context(), LocalDestination, Metadata,
            AgentToolRegistry.GetIndexesToolName, input);
        Assert.That(recovered.Succeeded, Is.True, recovered.ErrorCode);
        using var output = JsonDocument.Parse(recovered.StructuredContentJson!);
        Assert.Multiple(() =>
        {
            Assert.That(output.RootElement.GetProperty("indexes").GetArrayLength(), Is.Zero);
            Assert.That(source.Calls, Is.EqualTo(2), "Recovery requires a new explicit invocation.");
            Assert.That(sourceTokens[1], Is.Not.EqualTo(sourceTokens[0]));
            Assert.That(sourceTokens[1].IsCancellationRequested, Is.False);
            Assert.That(audit.Events, Has.Count.EqualTo(4));
            Assert.That(audit.Events[3].Outcome, Is.EqualTo(AgentAuditOutcome.Succeeded));
            Assert.That(audit.Events[2].InvocationId, Is.Not.EqualTo(audit.Events[0].InvocationId));
            Assert.That(JsonSerializer.Serialize(audit.Events), Does.Not.Contain("canary"));
        });
    }

    [Test]
    public async Task GetIndexesBoundsSerializedOutput()
    {
        var profile = Connection("indexes");
        var grant = new AgentPermissionGrant(PrincipalId, AgentInvocationScope.ForTurn(SessionId, TurnId),
            profile.SourceGenerationId!.Value, AgentPermission.ReadMetadata,
            AgentNamespaceScope.ForCollection(profile.Id, "db", "items"), LocalDestination, Metadata);
        var provider = new SequencePolicyProvider(Policy(98, grant));
        var longField = new string('x', 1_000);
        var source = new StubIndexSource { Page = new(Enumerable.Range(0, 200)
            .Select(number => new AgentMongoIndexSummary("idx" + number,
                Enumerable.Repeat(longField, 16).ToArray(), false, false, false)).ToArray(), false, true) };
        var registry = Registry(new StubProfileRepository([profile]), provider,
            new AgentPermissionEvaluator(provider), indexes: source);

        var result = await registry.InvokeAsync(Principal(98), Context(), LocalDestination, Metadata,
            AgentToolRegistry.GetIndexesToolName,
            $"{{\"connectionId\":\"{profile.Id:D}\",\"database\":\"db\",\"collection\":\"items\"}}");

        Assert.That(result.Succeeded, Is.True);
        Assert.That(Encoding.UTF8.GetByteCount(result.StructuredContentJson!), Is.LessThanOrEqualTo(256 * 1024));
        using var json = JsonDocument.Parse(result.StructuredContentJson!);
        Assert.That(json.RootElement.GetProperty("truncated").GetBoolean(), Is.True);
        Assert.That(json.RootElement.GetProperty("truncationReason").GetString(), Is.EqualTo("OutputLimit"));
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task GetIndexesPreservesSourceProjectionTruncation(bool projectionTruncated)
    {
        var profile = Connection("indexes");
        var grant = new AgentPermissionGrant(PrincipalId, AgentInvocationScope.ForTurn(SessionId, TurnId),
            profile.SourceGenerationId!.Value, AgentPermission.ReadMetadata,
            AgentNamespaceScope.ForCollection(profile.Id, "db", "items"), LocalDestination, Metadata);
        var provider = new SequencePolicyProvider(Policy(96, grant));
        var source = new StubIndexSource
        {
            Page = new([new AgentMongoIndexSummary("partial_1", ["a"], false, false, false)
                { PartialFilterFields = ["status"] }], projectionTruncated, true)
        };
        var audit = new RecordingAuditRepository();
        var registry = Registry(new StubProfileRepository([profile]), provider,
            new AgentPermissionEvaluator(provider), audit: audit, indexes: source);

        var result = await registry.InvokeAsync(Principal(96), Context(), LocalDestination, Metadata,
            AgentToolRegistry.GetIndexesToolName,
            $"{{\"connectionId\":\"{profile.Id:D}\",\"database\":\"db\",\"collection\":\"items\"}}");

        Assert.That(result.Succeeded, Is.True, result.ErrorCode);
        using var json = JsonDocument.Parse(result.StructuredContentJson!);
        Assert.Multiple(() =>
        {
            Assert.That(json.RootElement.GetProperty("truncated").GetBoolean(), Is.EqualTo(projectionTruncated));
            Assert.That(json.RootElement.GetProperty("indexes").GetArrayLength(), Is.EqualTo(1));
            Assert.That(json.RootElement.TryGetProperty("truncationReason", out _), Is.False,
                "Source truncation must not be misreported as registry OutputLimit.");
            Assert.That(source.Calls, Is.EqualTo(1));
            Assert.That(audit.Events, Has.Count.EqualTo(2));
            Assert.That(audit.Events[1].ItemCount, Is.EqualTo(1));
        });
    }

    private static ConnectionProfile Connection(string name) =>
        ConnectionProfile.Create(name, "mongodb://localhost:27017") with { SourceGenerationId = Guid.NewGuid() };

    private static AgentPrincipal Principal(long revision) => new(PrincipalId, AgentPrincipalOrigin.Internal, revision);

    private static AgentInvocationContext Context() => new(null, null, SessionId, TurnId);

    private static AgentPermissionGrant Grant(ConnectionProfile profile) =>
        new(PrincipalId, AgentInvocationScope.ForTurn(SessionId, TurnId), profile.SourceGenerationId!.Value, AgentPermission.ReadMetadata,
            AgentNamespaceScope.ForConnection(profile.Id), LocalDestination, Metadata);

    private static AgentAuthorizationPolicySnapshot Policy(long revision, params AgentPermissionGrant[] grants) =>
        AgentAuthorizationPolicySnapshot.Load(PrincipalId, AgentAuthorizationPolicySnapshot.CurrentSchemaVersion, revision, grants);
}
