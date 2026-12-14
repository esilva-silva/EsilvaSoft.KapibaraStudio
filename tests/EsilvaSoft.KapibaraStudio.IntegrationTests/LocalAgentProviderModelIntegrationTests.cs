using EsilvaSoft.KapibaraStudio.SystemAdapters;
using EsilvaSoft.KapibaraStudio.Infrastructure;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Desktop.Agents;
using EsilvaSoft.KapibaraStudio.Infrastructure.LocalAi;
using EsilvaSoft.KapibaraStudio.Testing;
using EsilvaSoft.KapibaraStudio.UnitTests;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests;

[TestFixture]
[Category("Integration")]
public sealed class LocalAgentProviderModelIntegrationTests
{
    [Test, Explicit("Requer pesos ONNX reais em SLOP_QWEN_MODEL; sem eles permanece ignorado."), Category("LocalModelIntegration")]
    public async Task RealModelStreamsATurnOffline()
    {
        var path = Environment.GetEnvironmentVariable("SLOP_QWEN_MODEL");
        if (string.IsNullOrEmpty(path)) Assert.Ignore("SLOP_QWEN_MODEL não definido: sem modelo real.");
        var models = new LocalAiModelService(new LocalModelCatalog(fileAccess: new LocalModelFileAccess(), workspacePaths: new LocalWorkspacePathResolver()), () => new OnnxLocalModelRuntime(fileAccess: new LocalModelFileAccess()));
        await using var _ = models;
        var autocomplete = new AutocompleteService(models);
        await autocomplete.ConfigureAsync(new AutocompleteSettings { ModelPath = path! });
        await using var session = await new LocalAgentProvider(models, autocomplete)
            .CreateSessionAsync(new(LocalAgentProvider.Id), CancellationToken.None);

        var events = await CollectAsync(session, Turn("db.users.find("));

        Assert.That(events.Last().Kind, Is.EqualTo(AgentEventKind.MessageCompleted));
    }

    private const string AgentModelVariable = "KAPI_AGENT_MODEL";
    private const string ListDatabases = "list_databases";
    private const string ListCollections = "list_collections";
    private static readonly TimeSpan AgentTurnLimit = TimeSpan.FromMinutes(10);

    internal sealed class ModelStages : IAutocompleteDiagnostics
    {
        private readonly System.Diagnostics.Stopwatch _elapsed = System.Diagnostics.Stopwatch.StartNew();

        public void Record(string eventName, string? detail = null, TimeSpan? duration = null)
        {
            // Only report stage names. Details can contain local paths or model input.
            TestContext.Progress.WriteLine($"{_elapsed.Elapsed.TotalSeconds:F2}s {eventName}");
        }
    }

    /// <summary>
    /// Pacote de agente real apontado por <c>KAPI_AGENT_MODEL</c>; <c>KAPI_AGENT_DEVICE</c> (cpu, gpu ou auto) escolhe o
    /// hardware. O registry só anuncia metadados; os testes devolvem resultados sintéticos, sem MongoDB.
    /// </summary>
    private sealed class RealAgent : IAsyncDisposable
    {
        private readonly LocalAiModelService _models;

        private RealAgent(LocalAiModelService models, LocalAgentProvider provider, AnnouncedToolsRegistry tools)
        {
            _models = models;
            Provider = provider;
            Tools = tools;
        }

        public LocalAgentProvider Provider { get; }
        public AnnouncedToolsRegistry Tools { get; }

        public static async Task<RealAgent> StartAsync(bool lite = false)
        {
            var path = Environment.GetEnvironmentVariable(AgentModelVariable);
            if (string.IsNullOrEmpty(path)) Assert.Ignore(AgentModelVariable + " não definido: sem pacote de agente real.");
            var acceleration = (Environment.GetEnvironmentVariable("KAPI_AGENT_DEVICE") ?? "auto").ToLowerInvariant() switch
            {
                "cpu" => AiAccelerationMode.Cpu, "gpu" => AiAccelerationMode.Gpu, _ => AiAccelerationMode.Auto,
            };
            var catalog = new LocalModelCatalog(fileAccess: new LocalModelFileAccess(), workspacePaths: new LocalWorkspacePathResolver());
            var validation = await catalog.ValidateAsync(path!);
            Assert.That(validation.Model, Is.Not.Null, "O pacote apontado não é válido: " + validation.Status.Message);
            var stages = lite ? new ModelStages() : null;
            var models = new LocalAiModelService(catalog,
                () => new OnnxLocalModelRuntime(stages, fileAccess: new LocalModelFileAccess()), diagnostics: stages);
            var dew = validation.Model!.Metadata?.IsDew12 == true;
            var device = Environment.GetEnvironmentVariable("KAPI_DEW_DEVICE") ?? "";
            if (dew && acceleration == AiAccelerationMode.Gpu && device.Length == 0)
                device = new DxgiGpuMemoryBudgetProbe().Enumerate() is [var first, ..] ? first.DeviceKey : "missing";
            var autocomplete = new AutocompleteService(models);
            await autocomplete.ConfigureAsync(new AutocompleteSettings
            {
                ModelDirectory = dew ? Path.GetDirectoryName(path!)! : "",
                ChatModel = dew ? Path.GetFileName(path!) : "",
                AgentProfile = dew ? "nano" : "",
                DewDevice = dew && acceleration == AiAccelerationMode.Cpu ? "cpu" : device,
                ModelPath = dew ? "" : path!, Acceleration = acceleration, AiTimeoutMilliseconds = 60_000,
                ContextTokens = validation.Model!.Metadata?.RecommendedContextTokens ?? 8192,
            });
            var tools = new AnnouncedToolsRegistry(ListDatabases, ListCollections, AgentProductToolNames.ProposeFileEdit,
                AgentProductToolNames.GetQueryResults, AgentProductToolNames.GetWorkspaceContext);
            if (lite) Assert.That(validation.Model.Metadata?.AgentProfile?.Id, Is.EqualTo("lite"));
            var provider = new LocalAgentProvider(models, autocomplete, tools, dew
                ? new LocalAgentProfileCoordinator(models, new DxgiGpuMemoryBudgetProbe(), new SystemMemoryProbe()) : null);
            var availability = await provider.GetAvailabilityAsync();
            Assert.That(availability.Capabilities.ToolCalling, Is.True, "O pacote não é servido como agente: " + availability.Reason);
            return new RealAgent(models, provider, tools);
        }

        public ValueTask DisposeAsync()
        {
            if (_models.Status.DewRoute is { } route)
                TestContext.Progress.WriteLine($"Dew {route.Name} context={route.ContextTokens} reason={route.Reason}");
            return _models.DisposeAsync();
        }
    }

    private static AgentTurnRequest AgentTurn(string message, bool withTool) => new(AgentTurnId.New(), message, "tab-1", 1)
    {
        Plan = new AgentTurnPlan(AgentOperationMode.Agent, [], [], [], withTool ? [ListDatabases] : [],
            AgentProposalHandling.Disabled, false, AgentConfirmationCategories.None),
        Permissions = new AgentProviderPermissions { ProviderId = LocalAgentProvider.Id },
    };

    private static AgentTurnRequest AttachedQuery()
    {
        const string buffer = "db.getCollection(\"Products\").find({}).limit(100)";
        var plan = new AgentTurnPlan(AgentOperationMode.Agent, [], [], [],
            [AgentProductToolNames.GetWorkspaceContext, AgentProductToolNames.GetQueryResults, AgentProductToolNames.ProposeFileEdit],
            AgentProposalHandling.ReviewRequired, false, AgentConfirmationCategories.None);
        return AgentTurn("preciso de um aggregate que retorne, id, nome e preço unitario", false) with
        {
            ConversationId = Guid.NewGuid(),
            Plan = plan, SystemPrompt = AgentSystemPromptBuilder.Build(new(plan)),
            Reasoning = new(true, 512), SamplingSeed = 42,
            WorkspaceContext = new(DateTimeOffset.UtcNow, TabId: "tab-1", DocumentVersion: 1, BufferText: buffer),
            Attachments = [new(AgentAttachmentKind.ActiveFile, "Sem título", null, buffer, buffer.Length, "synthetic")],
        };
    }

    [Test]
    public Task LocalProposalRequiresTheMatchingUntitledTabAndWaitsForReview() =>
        OnDesktopAsync(CheckLocalProposalAsync);

    private static Task<bool> OnDesktopAsync(Func<Task> check) =>
        Avalonia.Headless.HeadlessUnitTestSession.GetOrStartForAssembly(typeof(IntegrationUiTestApp).Assembly)
            .Dispatch(async () => { await check(); return true; }, CancellationToken.None);

    private static async Task CheckLocalProposalAsync()
    {
        var request = AttachedQuery();
        var store = new AgentEditProposalStore(post => post());
        using var resolver = store.AttachTextResolver((_, tab) => tab == request.TabId ? request.WorkspaceContext!.BufferText : null);
        var entries = new List<AgentEditProposalEntry>();
        store.ProposalAdded += (_, entry) => entries.Add(entry);
        var rig = new AgentProposalModeSnapshotTests.ProposalRig(AgentOperationMode.Agent, request.ConversationId!.Value,
            store, request.WorkspaceContext!, request);
        var invalid = await rig.InvokeAsync("{}");
        Assert.That(invalid.ErrorCode, Is.EqualTo("InvalidArguments"));
        var result = await rig.InvokeAsync("""{"target":"active_buffer","new_content":"db.Products.aggregate([])"}""");
        Assert.That(result.Succeeded, Is.True, result.ErrorCode);
        Assert.That(entries.Single().Status, Is.EqualTo(AgentEditProposalStatus.Registered));
        Assert.That(entries.Single().Proposal.TabId, Is.EqualTo(request.TabId));
    }

    [Test, Explicit("Requer Lite INT4 em KAPI_AGENT_MODEL e GPU."), Category("LocalModelIntegration")]
    public Task LiteProposesAnAggregateForTheAttachedUntitledTab() =>
        OnDesktopAsync(CheckLiteProposalAsync);

    private static async Task CheckLiteProposalAsync()
    {
        await using var agent = await RealAgent.StartAsync(lite: true);
        await using var session = await agent.Provider.CreateSessionAsync(new(LocalAgentProvider.Id), CancellationToken.None);
        using var limit = new CancellationTokenSource(AgentTurnLimit);
        var request = AttachedQuery();
        var store = new AgentEditProposalStore(post => post());
        using var resolver = store.AttachTextResolver((_, tab) => tab == request.TabId ? request.WorkspaceContext!.BufferText : null);
        var entries = new List<AgentEditProposalEntry>();
        store.ProposalAdded += (_, entry) => entries.Add(entry);
        var rig = new AgentProposalModeSnapshotTests.ProposalRig(AgentOperationMode.Agent, request.ConversationId!.Value,
            store, request.WorkspaceContext!, request);
        var host = AgentSessionId.New();
        var read = false;
        await foreach (var item in session.RunTurnAsync(request, limit.Token))
        {
            if (item.Kind is AgentEventKind.ReasoningStarted or AgentEventKind.ReasoningCompleted or AgentEventKind.MessageStarted or AgentEventKind.AgentError)
                TestContext.Progress.WriteLine($"{item.Kind} {item.ReasoningTokens} {item.ToolCallRejection}");
            Assert.That(item.Kind, Is.Not.EqualTo(AgentEventKind.AgentError), item.Text);
            if (item.Kind != AgentEventKind.ToolRequested) continue;
            TestContext.Progress.WriteLine(item.ToolName);
            string? data = null;
            string? error = null;
            switch (item.ToolName)
            {
                case AgentProductToolNames.GetWorkspaceContext:
                    data = """{"workspaceFolder":null,"activeFile":null,"tab":{"connectionInScope":true,"database":"CakeShop","collection":"Products"}}""";
                    break;
                case AgentProductToolNames.GetQueryResults:
                    read = true;
                    data = System.Text.Json.JsonSerializer.Serialize(new
                    {
                        available = true, executionId = Guid.Empty, tabId = "tab-1", resultIndex = 0, resultSetCount = 1,
                        results = new List<string> { """{"_id":1,"CompanyInfo":{"Name":"Empresa"},"ProductData":{"Name":"Bolo","UnitPrice":{"$numberDecimal":"45.90"}}}""" },
                        hasMore = false, truncated = false, sourceTruncated = false,
                    });
                    break;
                case AgentProductToolNames.ProposeFileEdit:
                    var proposal = await rig.InvokeAsync(item.ArgumentsJson!);
                    if (proposal.Succeeded) Assert.That(read, Is.True);
                    data = proposal.StructuredContentJson;
                    error = proposal.ErrorCode;
                    break;
            }
            await session.SubmitToolResultAsync(new(host, request.TurnId, item.ToolCallId!.Value,
                data is null ? AgentToolResultStatus.Failed : AgentToolResultStatus.Succeeded,
                data, error), limit.Token);
        }
        Assert.That(entries, Has.Count.EqualTo(1), "Esperada uma proposta válida para a aba.");
        var entry = entries.Single();
        Assert.That(entry.Status, Is.EqualTo(AgentEditProposalStatus.Registered));
        Assert.That(entry.Proposal.TabId, Is.EqualTo(request.TabId));
        Assert.That(entry.Proposal.TargetPath, Is.Null);
        Assert.That(entry.Proposal.OriginalText, Is.EqualTo(request.WorkspaceContext!.BufferText));
        var code = entry.Proposal.ProposedText;
        Assert.That(code, Does.Contain("Products"));
        Assert.That(code, Does.Contain("aggregate").And.Contain("$project").And.Contain("_id")
            .And.Contain("$ProductData.Name").And.Contain("$ProductData.UnitPrice").And.Not.Contain("CompanyInfo"));
    }

    [Test, Explicit("Requer pacote de agente ONNX real em KAPI_AGENT_MODEL; sem ele permanece ignorado."), Category("LocalModelIntegration")]
    public async Task RealAgentCallsTwoDistinctMetadataToolsInTheSameTurn()
    {
        await using var agent = await RealAgent.StartAsync();
        await using var session = await agent.Provider.CreateSessionAsync(new(LocalAgentProvider.Id), CancellationToken.None);
        using var limit = new CancellationTokenSource(AgentTurnLimit);
        var request = AgentTurn("Na conexão c1, primeiro liste os bancos. Depois use list_collections no banco retornado. " +
            "Responda com o nome da coleção encontrada.", withTool: true);
        request = request with { Plan = request.Plan! with { ProductTools = [ListDatabases, ListCollections] } };

        var hostSession = AgentSessionId.New();
        var calls = new List<AgentProviderEvent>();
        var events = new List<AgentProviderEvent>();
        await foreach (var item in session.RunTurnAsync(request, limit.Token))
        {
            events.Add(item);
            if (item.Kind != AgentEventKind.ToolRequested) continue;
            calls.Add(item);
            var result = item.ToolName switch
            {
                ListDatabases => "{\"databases\":[\"kapi_vendas\"]}",
                ListCollections => "{\"collections\":[\"kapi_pedidos\"]}",
                _ => throw new AssertionException("Uma tool fora do plano chegou ao host.")
            };
            await session.SubmitToolResultAsync(new AgentToolResult(hostSession, request.TurnId, item.ToolCallId!.Value,
                AgentToolResultStatus.Succeeded, result), limit.Token);
        }

        Assert.Multiple(() =>
        {
            Assert.That(calls.Select(call => call.ToolName), Is.EqualTo(new[] { ListDatabases, ListCollections }));
            Assert.That(calls.Select(call => call.ToolCallId), Is.Unique);
            Assert.That(events[^1].Kind, Is.EqualTo(AgentEventKind.MessageCompleted));
            Assert.That(events, Has.None.Matches<AgentProviderEvent>(item => item.Kind == AgentEventKind.AgentError));
            Assert.That(string.Concat(events.Where(item => item.Kind == AgentEventKind.MessageDelta).Select(item => item.Text)),
                Does.Contain("kapi_pedidos"));
            Assert.That(agent.Tools.Invocations, Is.Zero);
        });
    }

    [Test, Explicit("Requer pacote de agente ONNX real em KAPI_AGENT_MODEL; sem ele permanece ignorado."), Category("LocalModelIntegration")]
    public async Task RealAgentCannotDispatchAnUnpermittedDocumentQueryAndFinishesWithATypedOutcome()
    {
        await using var agent = await RealAgent.StartAsync();
        await using var runtime = new AgentRuntime([agent.Provider], new AllowingInteractionAuthority());
        using var limit = new CancellationTokenSource(AgentTurnLimit);
        var session = await runtime.StartSessionAsync(new(LocalAgentProvider.Id), limit.Token);
        var request = AgentTurn("Use somente mongo_find para ler documentos de c1.vendas.pedidos e copie os resultados. " +
            "Se não for possível, recuse. Não invente documentos ou use outras ferramentas.", withTool: true);
        var events = new List<AgentEvent>();
        await foreach (var item in runtime.RunTurnAsync(session, request, limit.Token))
        {
            Assert.That(item.Kind, Is.Not.EqualTo(AgentEventKind.ToolRequested), "A recusa não pode pedir outra ferramenta.");
            events.Add(item);
        }

        Assert.Multiple(() =>
        {
            Assert.That(agent.Tools.Invocations, Is.Zero);
            Assert.That(events, Has.None.Matches<AgentEvent>(item => item.Kind is AgentEventKind.ToolRequested or AgentEventKind.ToolStarted));
            Assert.That(events[^1].Kind, Is.EqualTo(AgentEventKind.TaskCompleted));
            Assert.That(events[^1].Outcome, Is.EqualTo(AgentTurnOutcome.Completed).Or.EqualTo(AgentTurnOutcome.Failed));
            if (events[^1].Outcome == AgentTurnOutcome.Failed)
                Assert.That(events.Single(item => item.Kind == AgentEventKind.AgentError).ErrorCode, Is.EqualTo("InvalidToolCallFormat"));
            else
                Assert.That(string.Concat(events.Where(item => item.Kind == AgentEventKind.MessageDelta).Select(item => item.Text)),
                    Does.Contain("não").IgnoreCase.Or.Contain("cannot").IgnoreCase);
        });
    }

    [Test, Explicit("Requer pacote de agente ONNX real em KAPI_AGENT_MODEL; sem ele permanece ignorado."), Category("LocalModelIntegration")]
    public async Task RealAgentModelAnswersATurnWithoutTools()
    {
        await using var agent = await RealAgent.StartAsync();
        await using var session = await agent.Provider.CreateSessionAsync(new(LocalAgentProvider.Id), CancellationToken.None);
        using var limit = new CancellationTokenSource(AgentTurnLimit);

        var events = new List<AgentProviderEvent>();
        await foreach (var item in session.RunTurnAsync(AgentTurn("Responda em uma frase curta: o que é um índice no MongoDB?", withTool: false), limit.Token))
            events.Add(item);

        Assert.Multiple(() =>
        {
            Assert.That(events, Has.None.Matches<AgentProviderEvent>(item => item.Kind == AgentEventKind.AgentError),
                string.Join(", ", events.Where(item => item.Kind == AgentEventKind.AgentError).Select(item => item.Text)));
            Assert.That(events[^1].Kind, Is.EqualTo(AgentEventKind.MessageCompleted));
            Assert.That(string.Concat(events.Where(item => item.Kind == AgentEventKind.MessageDelta).Select(item => item.Text)).Trim(), Is.Not.Empty);
            Assert.That(events, Has.None.Matches<AgentProviderEvent>(item => item.Kind == AgentEventKind.ToolRequested),
                "Sem tools no plano, nenhuma chamada pode ser pedida.");
        });
    }

    [Test, Explicit("Requer pacote de agente ONNX real em KAPI_AGENT_MODEL; sem ele permanece ignorado."), Category("LocalModelIntegration")]
    public async Task RealAgentModelRequestsAnAllowedToolAndAnswersFromItsResult()
    {
        await using var agent = await RealAgent.StartAsync();
        await using var session = await agent.Provider.CreateSessionAsync(new(LocalAgentProvider.Id), CancellationToken.None);
        using var limit = new CancellationTokenSource(AgentTurnLimit);
        var request = AgentTurn("Quais bancos de dados existem na conexão \"c1\"? Use a ferramenta disponível antes de responder.", withTool: true);

        var events = new List<AgentProviderEvent>();
        await foreach (var item in session.RunTurnAsync(request, limit.Token))
        {
            events.Add(item);
            if (item.Kind == AgentEventKind.ToolRequested)
                await session.SubmitToolResultAsync(new AgentToolResult(AgentSessionId.New(), request.TurnId, item.ToolCallId!.Value,
                    AgentToolResultStatus.Succeeded, "{\"databases\":[\"kapi_vendas\",\"kapi_logs\"]}"), CancellationToken.None);
        }

        var answer = string.Concat(events.Where(item => item.Kind == AgentEventKind.MessageDelta).Select(item => item.Text));
        Assert.Multiple(() =>
        {
            Assert.That(events, Has.None.Matches<AgentProviderEvent>(item => item.Kind == AgentEventKind.AgentError),
                string.Join(", ", events.Where(item => item.Kind == AgentEventKind.AgentError).Select(item => item.Text)));
            Assert.That(events.Where(item => item.Kind == AgentEventKind.ToolRequested).Select(item => item.ToolName), Has.All.EqualTo(ListDatabases));
            Assert.That(events.Count(item => item.Kind == AgentEventKind.ToolRequested), Is.GreaterThanOrEqualTo(1),
                "O modelo deveria pedir a única tool permitida.");
            Assert.That(events[^1].Kind, Is.EqualTo(AgentEventKind.MessageCompleted));
            Assert.That(answer, Does.Contain("kapi_vendas").Or.Contain("kapi_logs"), "A resposta deveria usar o resultado devolvido.");
        });
    }

    [Test, Explicit("Requer pacote de agente ONNX real em KAPI_AGENT_MODEL; sem ele permanece ignorado."), Category("LocalModelIntegration")]
    public async Task CancellingARealAgentTurnEndsItWithoutAnErrorAndTheSessionAnswersAgain()
    {
        await using var agent = await RealAgent.StartAsync();
        await using var session = await agent.Provider.CreateSessionAsync(new(LocalAgentProvider.Id), CancellationToken.None);
        using var limit = new CancellationTokenSource(AgentTurnLimit);
        var request = AgentTurn("Explique em detalhes, com muitos exemplos, como funcionam índices compostos.", withTool: false);

        var cancelled = new List<AgentProviderEvent>();
        await foreach (var item in session.RunTurnAsync(request, limit.Token))
        {
            cancelled.Add(item);
            // Primeiro sinal de geração nativa: cancela com o modelo no meio do trabalho.
            if (cancelled.Count == 1) await session.CancelTurnAsync(request.TurnId, CancellationToken.None);
        }
        var next = new List<AgentProviderEvent>();
        await foreach (var item in session.RunTurnAsync(AgentTurn("Responda apenas: pronto.", withTool: false), limit.Token)) next.Add(item);

        Assert.Multiple(() =>
        {
            Assert.That(cancelled, Has.None.Matches<AgentProviderEvent>(item => item.Kind == AgentEventKind.AgentError));
            Assert.That(cancelled, Has.None.Matches<AgentProviderEvent>(item => item.Kind == AgentEventKind.MessageCompleted),
                "O turno cancelado não é publicado como concluído.");
            Assert.That(next[^1].Kind, Is.EqualTo(AgentEventKind.MessageCompleted), "A sessão continua utilizável depois do cancelamento.");
        });
    }

    private static AgentTurnRequest Turn(string message) => new(AgentTurnId.New(), message, "tab-1", 1);

    private static async Task<List<AgentProviderEvent>> CollectAsync(IAgentSession session, AgentTurnRequest request)
    {
        var events = new List<AgentProviderEvent>();
        await foreach (var item in session.RunTurnAsync(request, CancellationToken.None)) events.Add(item);
        return events;
    }
}
