using System.Diagnostics;
using System.Text;
using System.Text.Json;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Media.Imaging;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Desktop;
using EsilvaSoft.KapibaraStudio.Desktop.Agents;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;
using EsilvaSoft.KapibaraStudio.Infrastructure;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;
using EsilvaSoft.KapibaraStudio.Testing;
using EsilvaSoft.KapibaraStudio.UnitTests;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using static EsilvaSoft.KapibaraStudio.Testing.LocalAgentScript;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests;

/// <summary>
/// KS-US05: o <see cref="LocalAgentProvider"/> real sobre a composição de produção (runtime, registry, política,
/// auditoria e LiteDB reais), com o modelo substituído por um roteiro. Não há pesos nem MongoDB: a fonte de metadados é
/// um espião, e é ele que prova que uma chamada negada não chega ao banco. Sucesso de tarefa com modelo real não é
/// medido aqui.
/// </summary>
[TestFixture]
[Category("Integration")]
public sealed class LocalAgentComposedRuntimeTests
{
    private const string ListDatabases = "list_databases";
    private const string Canary = "RACIOCINIO-CANARIO-7f3a91c2";
    private static readonly AutocompleteSettings Selected = new() { ModelPath = "models" };
    private static readonly AgentPlatformFacts Platform = new(HasWorkspaceFolder: false, ProductToolsAvailable: true, NativeToolsAvailable: false);

    private sealed class Composition : IAsyncDisposable
    {
        private readonly ConnectionCredentialRecoveryTests.Workspace? _ownedWorkspace;
        private readonly ServiceProvider _provider;

        public Composition(ScriptedAgentRuntime script, IAutocompleteDiagnostics? diagnostics = null, string? workspacePath = null)
        {
            Script = script;
            if (workspacePath is null)
            {
                _ownedWorkspace = new();
                workspacePath = _ownedWorkspace.Path;
            }
            Directory = Path.GetDirectoryName(workspacePath)!;
            var catalog = new CompletionCatalogFake { Validation = new(AgentModel(maxToolCalls: 4, maxResultBytes: 2048), new(LocalModelState.Available, "available")) };
            var services = new ServiceCollection();
            services.AddKapibaraStudioInfrastructure(workspacePath,
                new AgentPlatformOptions { InProcessToolExposureStage = AgentToolExposureStage.Metadata });
            services.RemoveAll<ILocalAiModelService>();
            services.AddSingleton<ILocalAiModelService>(_ => new LocalAiModelService(catalog, () => script, diagnostics: diagnostics));
            services.AddSingleton<WorkspaceService>();
            services.RemoveAll<IAgentProvider>();
            services.AddSingleton<ObservingLocalProvider>();
            services.AddSingleton<IAgentProvider>(provider => provider.GetRequiredService<ObservingLocalProvider>());
            services.RemoveAll<ISecretStore>();
            services.AddSingleton<ISecretStore, InMemoryProfileSecretStore>();
            services.RemoveAll<IMongoMetadataSource>();
            services.AddSingleton<IMongoMetadataSource>(Metadata);
            _provider = services.BuildServiceProvider();
        }

        public ScriptedAgentRuntime Script { get; }
        public MetadataSpy Metadata { get; } = new();
        public string Directory { get; }
        public T Get<T>() where T : notnull => _provider.GetRequiredService<T>();

        /// <summary>Salva o perfil e as permissões do provider local e devolve o plano efetivo do turno.</summary>
        public async Task<(ConnectionProfile Profile, AgentProviderPermissions Permissions, AgentTurnPlan Plan)> ConfigureAsync(
            bool selectConnection, CancellationToken cancellationToken)
        {
            await Get<IAutocompleteService>().ConfigureAsync(Selected, cancellationToken);
            var profile = ConnectionProfile.Create("Fixture privada", "mongodb://fixture.invalid:27017");
            await Get<IConnectionProfileRepository>().SaveAsync(profile, cancellationToken);
            var saved = await Get<IAgentProviderPermissionsRepository>().SaveAsync(AgentProviderPermissions.Default(LocalAgentProvider.Id) with
            {
                ConnectionScope = AgentConnectionScope.Selected,
                SelectedConnectionIds = selectConnection ? [profile.Id] : [],
                EnabledReadTools = [ListDatabases],
            }, expectedRevision: 0, cancellationToken);
            Assert.That(saved.Succeeded, Is.True, saved.ErrorCode);
            var plan = AgentModePolicy.Plan(AgentOperationMode.Agent, saved.Value!, Platform, requireExternalDestinationConsent: false);
            Assert.That(plan.ProductTools, Does.Contain(ListDatabases));
            return (profile, saved.Value!, plan);
        }

        public async Task<List<AgentEvent>> RunTurnAsync(string message, AgentProviderPermissions permissions, AgentTurnPlan plan,
            CancellationToken cancellationToken, string? authorizedContext = null)
        {
            var runtime = Get<IAgentRuntime>();
            var session = await runtime.StartSessionAsync(new AgentSessionOptions(LocalAgentProvider.Id), cancellationToken);
            var events = new List<AgentEvent>();
            try
            {
                var request = new AgentTurnRequest(AgentTurnId.New(), message, "fixture-tab", 0, authorizedContext)
                {
                    Plan = plan, Permissions = permissions, ConversationId = Guid.NewGuid(),
                };
                await foreach (var item in runtime.RunTurnAsync(session, request, cancellationToken)) events.Add(item);
            }
            finally
            {
                await runtime.CloseSessionAsync(session, CancellationToken.None);
            }
            return events;
        }

        public async ValueTask DisposeAsync()
        {
            await _provider.DisposeAsync();
            _ownedWorkspace?.Dispose();
        }
    }

    private sealed class ObservingLocalProvider(LocalAgentProvider inner) : IAgentProvider
    {
        public string ProviderId => inner.ProviderId;
        public bool IsLocal => true;
        public int SessionsStarted { get; private set; }
        public AgentProviderDescriptor Describe() => inner.Describe();
        public Task<AgentProviderStatus> GetStatusAsync(CancellationToken cancellationToken) => inner.GetStatusAsync(cancellationToken);
        public Task<IAgentSession> CreateSessionAsync(AgentSessionOptions options, CancellationToken cancellationToken)
        {
            SessionsStarted++;
            return inner.CreateSessionAsync(options, cancellationToken);
        }
    }

    [Test]
    public async Task APermittedMetadataCallRunsThroughTheRealRegistryAndTheAnswerUsesItsResult()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        await using var composition = new Composition(new ScriptedAgentRuntime());
        var (profile, permissions, plan) = await composition.ConfigureAsync(selectConnection: true, timeout.Token);
        composition.Metadata.Databases = ["vendas", "logs"];
        composition.Script
            .Then(Text(Call(ListDatabases, $"{{\"connectionId\":\"{profile.Id}\"}}")))
            .Then(Text("Há dois bancos."));

        var events = await composition.RunTurnAsync("Quais bancos existem?", permissions, plan, timeout.Token);

        var audit = await composition.Get<IAgentAuditRepository>().GetRecentAsync(20, timeout.Token);
        var toolMessage = composition.Script.Requests[1].ChatPrompt!.Messages.Single(message => message.Role == "tool").Content;
        Assert.Multiple(() =>
        {
            Assert.That(events[^1].Outcome, Is.EqualTo(AgentTurnOutcome.Completed));
            Assert.That(composition.Metadata.ListDatabaseNamesCalls, Is.EqualTo(1), "A chamada autorizada lê apenas nomes de bancos.");
            Assert.That(audit.Count(entry => entry.ToolName == ListDatabases && entry.Outcome == AgentAuditOutcome.Succeeded), Is.EqualTo(1));
            Assert.That(toolMessage, Does.Contain("vendas").And.Contain("logs").And.Contain("Succeeded"),
                "O resultado do registry volta ao modelo no envelope do contrato.");
            Assert.That(string.Concat(events.Where(item => item.Kind == AgentEventKind.MessageDelta).Select(item => item.Text)),
                Is.EqualTo("Há dois bancos."));
        });
    }

    [Test]
    public async Task ACallWithoutAGrantIsDeniedBeforeAnyMetadataReadAndTheModelSeesTheDenial()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        await using var composition = new Composition(new ScriptedAgentRuntime());
        var (profile, permissions, plan) = await composition.ConfigureAsync(selectConnection: false, timeout.Token);
        composition.Script
            .Then(Text(Call(ListDatabases, $"{{\"connectionId\":\"{profile.Id}\"}}")))
            .Then(Text("Não tenho permissão para essa conexão."));

        var events = await composition.RunTurnAsync("Quais bancos existem?", permissions, plan, timeout.Token);

        var audit = await composition.Get<IAgentAuditRepository>().GetRecentAsync(20, timeout.Token);
        var denial = audit.Single(entry => entry.ToolName == ListDatabases && entry.Outcome == AgentAuditOutcome.Denied);
        using var toolMessage = JsonDocument.Parse(
            composition.Script.Requests[1].ChatPrompt!.Messages.Single(message => message.Role == "tool").Content);
        Assert.Multiple(() =>
        {
            Assert.That(composition.Metadata.ListDatabaseNamesCalls, Is.Zero, "A recusa acontece antes de qualquer leitura no MongoDB.");
            Assert.That(denial.Outcome, Is.EqualTo(AgentAuditOutcome.Denied));
            Assert.That(denial.DecisionReason, Is.EqualTo(AgentAuditDecisionReason.PermissionMissing));
            Assert.That(toolMessage.RootElement.GetProperty("status").GetString(), Is.EqualTo("Denied"));
            Assert.That(toolMessage.RootElement.GetProperty("error").GetString(), Is.EqualTo("PermissionDenied"));
            Assert.That(toolMessage.RootElement.GetProperty("result").GetString(), Does.Not.Contain(profile.Name)
                .And.Not.Contain("fixture.invalid"), "A recusa não revela a conexão.");
            Assert.That(events[^1].Outcome, Is.EqualTo(AgentTurnOutcome.Completed), "O turno segue e o modelo pode explicar a recusa.");
        });
    }

    [TestCase("mongo_find")]
    [TestCase("mongo_count")]
    [TestCase("sample_documents")]
    [TestCase("mongo_find_one")]
    [TestCase("get_document")]
    [TestCase("mongo_distinct")]
    [TestCase("mongo_explain")]
    [TestCase("get_collection_schema")]
    [TestCase("insert_one")]
    [TestCase("update_one")]
    [TestCase("delete_one")]
    [TestCase("create_index")]
    [TestCase("drop_index")]
    public async Task APermanentlyRefusedToolNameNeverReachesTheRegistryPolicyAuditOrMongo(string refused)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        await using var composition = new Composition(new ScriptedAgentRuntime());
        var (profile, permissions, plan) = await composition.ConfigureAsync(selectConnection: true, timeout.Token);
        composition.Script.Then(Text(Call(refused, $"{{\"connectionId\":\"{profile.Id}\",\"database\":\"vendas\",\"collection\":\"pedidos\"}}")));

        var events = await composition.RunTurnAsync("Consulte os pedidos diretamente.", permissions, plan, timeout.Token);

        var registry = composition.Get<IAgentToolRegistry>();
        var audit = await composition.Get<IAgentAuditRepository>().GetRecentAsync(20, timeout.Token);
        Assert.Multiple(() =>
        {
            Assert.That(events, Has.None.Matches<AgentEvent>(item => item.Kind == AgentEventKind.ToolRequested));
            Assert.That(events[^1].Outcome, Is.EqualTo(AgentTurnOutcome.Failed), "A aprovação do usuário nem chega a ser pedida.");
            Assert.That(composition.Script.Requests[0].ChatPrompt!.ToolsJson, Does.Not.Contain(refused), "O nome nunca é anunciado ao modelo.");
            Assert.That(registry.FindInProcessDescriptor(LocalAgentProvider.Id, refused), Is.Null);
            Assert.That(registry.GetInProcessInputSchemaJson(LocalAgentProvider.Id, refused), Is.Null);
            Assert.That(audit, Is.Empty, "Nada é auditado porque nada foi invocado.");
            Assert.That(composition.Metadata.TotalCalls, Is.Zero);
        });
    }

    [Test]
    public async Task RawReasoningStaysInReasoningEventsAndOutOfAuditPersistenceAndTheNextPrompts()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        string directory;
        await using (var composition = new Composition(new ScriptedAgentRuntime()))
        {
            directory = composition.Directory;
            var (profile, permissions, plan) = await composition.ConfigureAsync(selectConnection: true, timeout.Token);
            composition.Script
                .Then(Token(ThinkStart), Text("Vou listar. "), Text(Canary), Token(ThinkEnd),
                    Text(Call(ListDatabases, $"{{\"connectionId\":\"{profile.Id}\"}}")))
                .Then(Text("Pronto."))
                .Then(Text("Segundo turno."));

            var first = await composition.RunTurnAsync("Quais bancos existem?", permissions, plan, timeout.Token);
            var second = await composition.RunTurnAsync("E agora?", permissions, plan, timeout.Token);

            var audit = await composition.Get<IAgentAuditRepository>().GetRecentAsync(50, timeout.Token);
            var carriers = first.Concat(second).Where(item => JsonSerializer.Serialize(item).Contains(Canary, StringComparison.Ordinal)).ToArray();
            var prompts = composition.Script.Requests.Skip(1)
                .Select(request => string.Concat(request.ChatPrompt!.Messages.Select(message => message.Content)) + request.ChatPrompt.ToolsJson);
            var persisted = await composition.Get<LiteDbConnectionProfileRepository>().FindCollectionsContainingAsync([Canary]);
            Assert.Multiple(() =>
            {
                Assert.That(carriers, Is.Not.Empty, "Controle positivo: o canário foi mesmo publicado como raciocínio.");
                Assert.That(carriers.Select(item => item.Kind), Has.All.EqualTo(AgentEventKind.ReasoningDelta),
                    "Só o evento de raciocínio carrega o texto; mensagem, tool e conclusão não.");
                Assert.That(audit, Is.Not.Empty);
                Assert.That(JsonSerializer.Serialize(audit), Does.Not.Contain(Canary), "Auditoria não recebe raciocínio.");
                Assert.That(prompts, Has.None.Contains(Canary),
                    "O raciocínio não volta ao modelo no passo seguinte nem no turno seguinte.");
                Assert.That(persisted, Is.Empty, "Nenhuma coleção do LiteDB guarda o raciocínio sem opt-in.");
            });
        }

        Assert.That(ContainsInFiles(directory, Canary), Is.False, "Nenhum arquivo do workspace, nem sidecar, contém o raciocínio.");
    }

    [Test, NonParallelizable]
    public async Task ToolResultAndNativeDiagnosticStayOutOfWorkspaceSnapshotContextAndLog()
    {
        const string toolMarker = "tool-canary-2e9a01b1";
        const string diagnosticMarker = "diagnostic-canary-55bd431e";
        const string credential = "ghp_xi31qzqktt1nhjv2nzmnqj122qq02mrsgvx0";
        const string safeBuffer = "const authorizedBufferCanary = 1;";
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        var headless = HeadlessUnitTestSession.GetOrStartForAssembly(typeof(IntegrationUiTestApp).Assembly);
        await headless.Dispatch(async () =>
        {
            using var log = new StringWriter();
            using var listener = new TextWriterTraceListener(log);
            Trace.Listeners.Add(listener);
            try
            {
                await using var composition = new Composition(new ScriptedAgentRuntime(), new AutocompleteDiagnostics());
                var sessions = composition.Get<IWorkspaceSessionRepository>();
                using var workspace = new WorkspaceViewModel(composition.Get<WorkspaceService>(), sessions);
                await workspace.InitializeAsync();
                workspace.ActiveTab!.Text = safeBuffer;
                var (profile, permissions, plan) = await composition.ConfigureAsync(selectConnection: true, timeout.Token);
                composition.Metadata.Databases = [toolMarker];
                composition.Script
                    .Then(Text(Call(ListDatabases, $"{{\"connectionId\":\"{profile.Id}\"}}")))
                    .Then(new ScriptedAgentStep { Failure = new InvalidOperationException(diagnosticMarker + " " + credential) });

                var contextProvider = composition.Get<IAgentContextProvider>();
                Task<AgentContextSnapshot> CaptureAsync()
                {
                    var context = workspace.CaptureWorkspace();
                    return contextProvider.CaptureAsync(new AgentContextCaptureRequest(context.TabId!, context.DocumentVersion!.Value,
                        EditorText: context.BufferText), timeout.Token);
                }

                var original = await CaptureAsync();
                var events = await composition.RunTurnAsync("Liste os bancos.", permissions, plan, timeout.Token, original.AuthorizedContext);
                await workspace.SaveSessionAsync();
                var stored = JsonSerializer.Serialize(await sessions.LoadSessionAsync());
                var contextJson = JsonSerializer.Serialize(await CaptureAsync());
                var tool = composition.Script.Requests[1].ChatPrompt!.Messages.Single(message => message.Role == "tool");
                var user = composition.Script.Requests[0].ChatPrompt!.Messages.Single(message => message.Role == "user");
                var diagnosticLog = log.ToString();
                Assert.Multiple(() =>
                {
                    Assert.That(composition.Metadata.ListDatabaseNamesCalls, Is.EqualTo(1));
                    Assert.That(tool.Content, Does.Contain(toolMarker), "Controle positivo: o resultado entrou no passo da tool.");
                    Assert.That(events[^1].Outcome, Is.EqualTo(AgentTurnOutcome.Failed));
                    Assert.That(diagnosticLog, Does.Contain("autocomplete.ai.failure InvalidOperationException"));
                    Assert.That(stored, Does.Contain(safeBuffer));
                    Assert.That(contextJson, Does.Contain(safeBuffer));
                    Assert.That(user.Content, Does.Contain(safeBuffer));
                    foreach (var target in new[] { stored, contextJson, user.Content, diagnosticLog })
                        Assert.That(target, Does.Not.Contain(toolMarker).And.Not.Contain(diagnosticMarker).And.Not.Contain(credential));
                });
            }
            finally { Trace.Listeners.Remove(listener); }
            return true;
        }, timeout.Token);
    }

    [TestCase(false, TestName = "CompletedLocalConversationRestoresHistoryAndToolWithoutReplay")]
    [TestCase(true, TestName = "InterruptedLocalGenerationRestoresTheCheckpointWithoutReplay")]
    public async Task ReopeningLocalConversationOnlyRestoresStoredState(bool interrupt)
    {
        const string first = "Liste os bancos.";
        const string answer = "O banco disponível é vendas.";
        const string second = "Agora explique a resposta.";
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        using var files = new ConnectionCredentialRecoveryTests.Workspace();
        var headless = HeadlessUnitTestSession.GetOrStartForAssembly(typeof(IntegrationUiTestApp).Assembly);
        await headless.Dispatch(async () =>
        {
            AgentConversation stored;
            await using (var writer = new Composition(new ScriptedAgentRuntime(), workspacePath: files.Path))
            {
                var (profile, _, _) = await writer.ConfigureAsync(selectConnection: true, timeout.Token);
                writer.Metadata.Databases = ["vendas"];
                writer.Script.Then(Text(Call(ListDatabases, $"{{\"connectionId\":\"{profile.Id}\"}}")))
                    .Then(Text(answer))
                    .Then(new ScriptedAgentStep { HoldAtEnd = true });

                await using var chat = CreateLocalChat(writer, new() { SelectedProviderId = LocalAgentProvider.Id, SelectedMode = AgentOperationMode.Agent });
                await chat.Initialization;
                chat.ComposerText = first;
                Assert.That(chat.SendCommand.CanExecute(null), Is.True);
                await chat.SendCommand.ExecuteAsync(null).WaitAsync(timeout.Token);
                await chat.LastSave.WaitAsync(timeout.Token);
                Assert.That(writer.Metadata.ListDatabaseNamesCalls, Is.EqualTo(1));
                Assert.That(chat.ActiveConversation.Items.OfType<AgentToolCallItem>().Single().PersistedOutcome,
                    Is.EqualTo(AgentToolResultStatus.Succeeded));
                var id = chat.ActiveConversation.Id;
                var conversations = writer.Get<IAgentConversationRepository>();
                Assert.That(conversations, Is.SameAs(writer.Get<IWorkspaceSessionRepository>()));
                var completed = (await conversations.GetAsync(id, timeout.Token)).Value!;
                Assert.That(completed.HasPendingLocalTurn, Is.False);
                await writer.Get<IWorkspaceSessionRepository>().SaveSessionAsync(new WorkspaceSession
                {
                    Preferences = new() { AgentPanel = chat.CapturePreferences() }
                });

                if (interrupt)
                {
                    chat.ComposerText = second;
                    var sending = chat.SendCommand.ExecuteAsync(null);
                    await writer.Script.Held.Task.WaitAsync(timeout.Token);
                    Assert.That(chat.IsBusy, Is.True);
                    var checkpoint = (await conversations.GetAsync(id, timeout.Token)).Value!;
                    Assert.That(checkpoint.HasPendingLocalTurn, Is.True, "O checkpoint deve ser durável antes da geração.");
                    Assert.That(checkpoint.Revision, Is.GreaterThan(completed.Revision));
                    await chat.DisposeAsync();
                    await sending.WaitAsync(timeout.Token);
                }

                stored = (await conversations.GetAsync(id, timeout.Token)).Value!;
                Assert.That(stored.HasPendingLocalTurn, Is.EqualTo(interrupt));
            }

            // The previous DI owner has been disposed before the same workspace is opened again.
            await using var reader = new Composition(new ScriptedAgentRuntime(), workspacePath: files.Path);
            var preferences = (await reader.Get<IWorkspaceSessionRepository>().LoadSessionAsync()).Preferences.AgentPanel!;
            await using var restored = CreateLocalChat(reader, preferences);
            await restored.Initialization.WaitAsync(timeout.Token);
            string[] expectedText = interrupt ? [first, answer, second] : [first, answer];
            var notices = restored.ActiveConversation.Items.OfType<AgentChatNoticeItem>()
                .Where(notice => notice.PersistenceKey == AgentChatConversation.InterruptedLocalTurnNoticeKey).ToArray();
            Assert.Multiple(() =>
            {
                Assert.That(restored.ActiveConversation.Id, Is.EqualTo(stored.Id));
                Assert.That(restored.ActiveConversation.Revision, Is.EqualTo(stored.Revision));
                Assert.That(restored.IsBusy, Is.False);
                Assert.That(restored.ActiveConversation.Items.OfType<AgentChatMessageItem>().Select(message => message.Content),
                    Is.EqualTo(expectedText));
                var tool = restored.ActiveConversation.Items.OfType<AgentToolCallItem>().Single();
                Assert.That((tool.ToolName, tool.PersistedOutcome), Is.EqualTo((ListDatabases, AgentToolResultStatus.Succeeded)));
                Assert.That(notices, Has.Length.EqualTo(interrupt ? 1 : 0));
                Assert.That(reader.Get<ObservingLocalProvider>().SessionsStarted, Is.Zero);
                Assert.That(reader.Metadata.TotalCalls, Is.Zero);
                Assert.That(reader.Script.Initializations, Is.Zero);
                Assert.That(reader.Script.Requests, Is.Empty);
            });
            if (interrupt) RenderRestoredNotice(restored, notices.Single().Content);
            return true;
        }, timeout.Token);
    }

    private static AgentChatViewModel CreateLocalChat(Composition composition, AgentPanelPreferences preferences) =>
        new(new AgentChatServices(composition.Get<IAgentRuntime>(),
                new FakeAgentCatalog(FakeAgentCatalog.Local(LocalAgentProvider.Id, "IA local") with { SupportsToolCalling = true }), null)
            {
                Conversations = composition.Get<IAgentConversationRepository>(),
                Permissions = composition.Get<IAgentProviderPermissionsRepository>(),
            }, new AgentChatTabFixture(), preferences);

    private static void RenderRestoredNotice(AgentChatViewModel chat, string expected)
    {
        var app = Avalonia.Application.Current!;
        var previousTheme = app.RequestedThemeVariant;
        var window = new Window { Width = 380, Height = 620, Content = new AgentChatPanel { DataContext = chat } };
        try
        {
            window.Show();
            var directory = UiEvidenceDirectory.Current();
            Directory.CreateDirectory(directory);
            foreach (var theme in new[] { ThemeVariant.Light, ThemeVariant.Dark })
            {
                app.RequestedThemeVariant = theme;
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();
                Assert.That(window.GetVisualDescendants().OfType<TextBlock>().Any(block => block.IsVisible && block.Text == expected),
                    Is.True, "O aviso de interrupção deve estar visível no painel.");
                using var frame = window.CaptureRenderedFrame();
                frame!.Save(Path.Combine(directory, $"agent-local-interrupted-{theme}.png"), new PngBitmapEncoderOptions());
            }
        }
        finally
        {
            window.Close();
            app.RequestedThemeVariant = previousTheme;
        }
    }

    /// <summary>Varredura de bytes do LiteDB e de qualquer sidecar, em UTF-8 e UTF-16LE.</summary>
    private static bool ContainsInFiles(string directory, string canary)
    {
        if (!Directory.Exists(directory)) return false;
        var patterns = new[] { Encoding.UTF8.GetBytes(canary), Encoding.Unicode.GetBytes(canary) };
        foreach (var path in Directory.EnumerateFiles(directory, "*", SearchOption.AllDirectories))
        {
            byte[] bytes;
            try { bytes = File.ReadAllBytes(path); }
            catch (FileNotFoundException) { continue; }
            if (patterns.Any(pattern => bytes.AsSpan().IndexOf(pattern) >= 0)) return true;
        }
        return false;
    }

    private sealed class MetadataSpy : IMongoMetadataSource
    {
        public IReadOnlyList<string> Databases { get; set; } = [];
        public int ListDatabaseNamesCalls { get; private set; }
        public int TotalCalls { get; private set; }

        public Task<BoundedMetadataResult<string>> ListDatabaseNamesBoundedAsync(ConnectionProfile profile, int maximum,
            CancellationToken cancellationToken)
        {
            ListDatabaseNamesCalls++;
            TotalCalls++;
            return Task.FromResult(new BoundedMetadataResult<string>(Databases, false));
        }

        private T Unexpected<T>() { TotalCalls++; throw new NotSupportedException("Leitura não prevista neste cenário."); }

        public Task<IReadOnlyList<string>> ListDatabaseNamesAsync(ConnectionProfile profile, CancellationToken cancellationToken) =>
            Unexpected<Task<IReadOnlyList<string>>>();
        public Task<IReadOnlyList<CollectionEntry>> ListCollectionNamesAsync(ConnectionProfile profile, string database,
            CancellationToken cancellationToken) => Unexpected<Task<IReadOnlyList<CollectionEntry>>>();
        public Task<BoundedMetadataResult<CollectionEntry>> ListCollectionNamesBoundedAsync(ConnectionProfile profile, string database,
            int maximum, CancellationToken cancellationToken) => Unexpected<Task<BoundedMetadataResult<CollectionEntry>>>();
        public Task<CollectionDefinition?> GetCollectionDefinitionAsync(ConnectionProfile profile, string database, string collection,
            CancellationToken cancellationToken) => Unexpected<Task<CollectionDefinition?>>();
        public Task<IReadOnlyList<IndexInfo>> ListIndexesAsync(ConnectionProfile profile, string database, string collection,
            CancellationToken cancellationToken) => Unexpected<Task<IReadOnlyList<IndexInfo>>>();
        public Task<IReadOnlyList<SampledDocument>> SampleSchemaAsync(ConnectionProfile profile, string database, string collection,
            SchemaSampleOptions options, CancellationToken cancellationToken) => Unexpected<Task<IReadOnlyList<SampledDocument>>>();
        public Task<ConcreteCollectionSchemaSampleResult> SampleConcreteCollectionSchemaBoundedAsync(ConnectionProfile profile,
            string database, string collection, SchemaSampleOptions options, int maximumProjectedBytes,
            CancellationToken cancellationToken) => Unexpected<Task<ConcreteCollectionSchemaSampleResult>>();
    }
}
