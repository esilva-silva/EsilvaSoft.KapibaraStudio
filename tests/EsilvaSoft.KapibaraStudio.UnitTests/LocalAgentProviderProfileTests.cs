using System.Text;
using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;
using EsilvaSoft.KapibaraStudio.Testing;
using static EsilvaSoft.KapibaraStudio.Testing.LocalAgentScript;
using ScriptedRuntime = EsilvaSoft.KapibaraStudio.Testing.ScriptedAgentRuntime;
using Step = EsilvaSoft.KapibaraStudio.Testing.ScriptedAgentStep;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

/// <summary>
/// Plano Agent DirectML, B3/B4: o agente local consulta o perfil antes de carregar, roteia para o pacote do perfil
/// escolhido, aplica os limites do perfil no runtime e percorre a cadeia de queda depois de uma falha. Sem pesos, sem
/// GPU e sem rede: orçamento DXGI e memória são valores dados.
/// </summary>
[TestFixture]
public sealed class LocalAgentProviderProfileTests
{
    private static readonly int[] DewRetryWindows = [512, 512, 4096];
    private static readonly string[] ExpectedRoles = ["system", "user", "assistant", "user"];
    private const long GiB = 1024L * 1024 * 1024;
    private const string ListDatabases = "list_databases";

    private sealed class FolderCatalog(params AgentModelProfile[] installed) : ILocalModelCatalog
    {
        public string DefaultDirectory => "models";
        public List<string> Validated { get; } = [];
        /// <summary>Packages in other folders that declare a profile in their metadata <c>profile</c> block.</summary>
        public Dictionary<string, LocalModelAgentProfileMetadata> Declared { get; } = new(StringComparer.OrdinalIgnoreCase);

        private LocalModelDefinition? Package(string folder)
        {
            var profile = installed.FirstOrDefault(item => string.Equals(item.InstallFolderName, folder, StringComparison.OrdinalIgnoreCase));
            var declared = Declared.GetValueOrDefault(folder);
            if (profile is null && declared is null && folder != "custom-agent") return null;
            var model = AgentModel(maxToolCalls: 10, maxResultBytes: 8192) with { Id = folder, Name = folder, Path = Path.Combine("models", folder) };
            if (declared?.Variant == "dml-int4-kq")
                return model with { Metadata = model.Metadata! with { AgentProfile = declared, ModelId = "kapi.dew.mongo", Version = "1.2.0", Architecture = "qwen3" } };
            return model with { Metadata = model.Metadata! with { AgentProfile = declared } };
        }

        public Task<IReadOnlyList<LocalModelValidation>> DiscoverAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<LocalModelValidation>>(installed.Select(profile => profile.InstallFolderName).Concat(Declared.Keys)
                .Select(folder => new LocalModelValidation(Package(folder), new(LocalModelState.Available, "available"))).ToArray());

        public Task<LocalModelValidation> ValidateAsync(string path, CancellationToken cancellationToken = default)
        {
            var folder = Path.GetFileName(path);
            lock (Validated) Validated.Add(folder);
            return Task.FromResult(Package(folder) is { } model
                ? new LocalModelValidation(model, new(LocalModelState.Available, "available"))
                : new LocalModelValidation(null, new(LocalModelState.MissingFiles, "missing")));
        }
    }

    private sealed class FixedBudget(GpuBudgetResult result) : IGpuMemoryBudgetProbe
    {
        public Task<IReadOnlyList<GpuMemoryBudget>> QueryAllAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<GpuMemoryBudget>>(result.Budget is { } gpu ? [gpu] : []);
        public Task<GpuBudgetResult> QueryAsync(CancellationToken cancellationToken = default) => Task.FromResult(result);
    }

    private sealed class FixedRam(long? bytes) : ISystemMemoryProbe
    {
        public long? GetAvailablePhysicalBytes() => bytes;
    }

    private static GpuBudgetResult Free(double gib) => GpuBudgetResult.Of(new("GPU", (long)(gib * GiB), 0, 16 * GiB));

    private sealed class Harness : IAsyncDisposable
    {
        public Harness(ScriptedRuntime runtime, GpuBudgetResult budget, AutocompleteSettings settings, params AgentModelProfile[] installed)
        {
            Runtime = runtime;
            Catalog = new FolderCatalog(installed);
            Clock = new ManualTimeProvider();
            Models = new LocalAiModelService(Catalog, () => Runtime, timeProvider: Clock);
            Autocomplete = new AutocompleteService(Models);
            Profiles = new LocalAgentProfileCoordinator(Models, new FixedBudget(budget), new FixedRam(32 * GiB));
            Provider = new LocalAgentProvider(Models, Autocomplete, new AnnouncedToolsRegistry(ListDatabases), Profiles);
            Settings = settings;
        }

        public ScriptedRuntime Runtime { get; }
        public FolderCatalog Catalog { get; }
        public ManualTimeProvider Clock { get; }
        public LocalAiModelService Models { get; }
        public AutocompleteService Autocomplete { get; }
        public LocalAgentProfileCoordinator Profiles { get; }
        public LocalAgentProvider Provider { get; }
        public AutocompleteSettings Settings { get; }

        public async Task<IAgentSession> StartAsync()
        {
            await Autocomplete.ConfigureAsync(Settings);
            return await Provider.CreateSessionAsync(new(LocalAgentProvider.Id), CancellationToken.None);
        }

        public ValueTask DisposeAsync() => Models.DisposeAsync();
    }

    private static AutocompleteSettings Agent(AgentModelProfile profile, string agentProfile = "") =>
        new() { ChatModel = profile.InstallFolderName, AgentProfile = agentProfile };

    private static AgentTurnRequest Turn(AgentReasoningOptions? reasoning = null) =>
        new(AgentTurnId.New(), "quais bancos existem?", "tab-1", 1)
        {
            Plan = new AgentTurnPlan(AgentOperationMode.Agent, [], [], [], [ListDatabases], AgentProposalHandling.Disabled, false,
                AgentConfirmationCategories.None),
            Permissions = new AgentProviderPermissions { ProviderId = LocalAgentProvider.Id },
            Reasoning = reasoning,
        };

    private static async Task<List<AgentProviderEvent>> RunAsync(IAgentSession session, AgentTurnRequest request, string? toolData = null)
    {
        var events = new List<AgentProviderEvent>();
        await foreach (var item in session.RunTurnAsync(request, CancellationToken.None))
        {
            events.Add(item);
            if (item.Kind == AgentEventKind.ToolRequested && toolData is not null)
                await session.SubmitToolResultAsync(new(AgentSessionId.New(), request.TurnId, item.ToolCallId!.Value,
                    AgentToolResultStatus.Succeeded, toolData, null), CancellationToken.None);
        }
        return events;
    }

    private static string? ErrorOf(IEnumerable<AgentProviderEvent> events) =>
        events.LastOrDefault(item => item.Kind == AgentEventKind.AgentError)?.Text;

    [Test]
    public async Task DewRetriesOnlyTheGenerationAfterTheToolOnCpu()
    {
        var runtime = new ScriptedRuntime().Then(Text(Call(ListDatabases)))
            .Then(new Step { Failure = new LocalModelContextException("overflow") }).Then(Text("Pronto."));
        var budget = GpuBudgetResult.Of(new("MX550", 2 * GiB, 0, 2 * GiB) { DeviceKey = "mx" });
        var nano = AgentModelProfiles.Nano;
        await using var harness = new Harness(runtime, budget, Agent(nano, "nano"), nano);
        harness.Catalog.Declared[nano.InstallFolderName] = new()
        {
            Id = "nano", MaxLength = 4096, Variant = "dml-int4-kq", ExecutionProvider = "dml"
        };
        await using var session = await harness.StartAsync();
        var events = await RunAsync(session, Turn(), "database_a");
        Assert.That(ErrorOf(events), Is.Null);
        Assert.That(events.Count(e => e.Kind == AgentEventKind.ToolRequested), Is.EqualTo(1));
        Assert.That(runtime.Requests.Select(r => r.ContextTokens), Is.EqualTo(DewRetryWindows));
        Assert.That(runtime.Requests.Last().ChatPrompt!.Messages.Single(m => m.Role == "tool").Content, Does.Contain("database_a"));
        Assert.That(harness.Profiles.Current?.Selection.DewRoute?.IsCpu, Is.True);
    }

    [Test]
    public async Task TheLiteProfileCapsTheWindowNewTokensAndToolResultsOfThePackage()
    {
        var runtime = new ScriptedRuntime().Then(Text(Call(ListDatabases))).Then(Text("Pronto."));
        await using var harness = new Harness(runtime, Free(16), Agent(AgentModelProfiles.Lite), AgentModelProfiles.Lite);
        await using var session = await harness.StartAsync();
        var data = JsonSerializer.Serialize(Enumerable.Range(0, 400).Select(index => new { name = "banco_" + index }).ToArray());

        var events = await RunAsync(session, Turn(), data);

        var first = runtime.Requests[0];
        using var tool = JsonDocument.Parse(runtime.Requests[1].ChatPrompt!.Messages.Single(message => message.Role == "tool").Content);
        var result = tool.RootElement.GetProperty("result").GetString()!;
        var resultBytes = Encoding.UTF8.GetByteCount(result);
        Assert.Multiple(() =>
        {
            Assert.That(ErrorOf(events), Is.Null);
            Assert.That(first.MaxLength, Is.EqualTo(4096), "max_length do perfil antes do generator.");
            Assert.That(first.ContextTokens, Is.EqualTo(4096));
            Assert.That(first.MaximumTokens, Is.LessThanOrEqualTo(512));
            Assert.That(resultBytes, Is.InRange(4093, 4096), "O pacote aceita 8192; o perfil Lite, 4096, cortado por bytes UTF-8.");
            Assert.That(data, Does.StartWith(result), "Mesmo formato dos dados de treino: prefixo do resultado, sem reestruturar o JSON.");
            Assert.That(tool.RootElement.GetProperty("truncated").GetBoolean(), Is.True);
        });
    }

    [Test]
    public async Task APackageDeclaringTheLiteProfileInItsMetadataIsRoutedAndItsOwnLimitsGovern()
    {
        const string folder = "KapiCoder-Mongo-Agent-Lite-local-ONNX-dml-int4-b32";
        var runtime = new ScriptedRuntime().Then(Text(Call(ListDatabases))).Then(Text("Pronto."));
        await using var harness = new Harness(runtime, Free(16), new AutocompleteSettings { ChatModel = folder });
        harness.Catalog.Declared[folder] = new LocalModelAgentProfileMetadata
        {
            Id = "lite", Variant = "dml-int4-b32", MaxLength = 2048, ExperimentalMaxLength = 8192, MaxNewTokensPerGeneration = 300,
            MaxToolCallsPerTurn = 3, MaxToolResultBytes = 1000, ReserveMarginMiB = 512, TargetVramPeakMiB = 4608, TargetRamPeakMiB = 2560,
        };
        await using var session = await harness.StartAsync();
        var data = new string('x', 3000);

        var events = await RunAsync(session, Turn(), data);

        var first = runtime.Requests[0];
        using var tool = JsonDocument.Parse(runtime.Requests[1].ChatPrompt!.Messages.Single(message => message.Role == "tool").Content);
        Assert.Multiple(() =>
        {
            Assert.That(ErrorOf(events), Is.Null);
            Assert.That(harness.Profiles.Current?.Profile?.Id, Is.EqualTo("lite"), "O bloco profile identifica o pacote fora da pasta de download.");
            Assert.That(harness.Models.LoadedModel!.Path, Does.EndWith(folder));
            Assert.That(first.MaxLength, Is.EqualTo(2048), "max_length vem do pacote, não da tabela embutida.");
            Assert.That(first.MaximumTokens, Is.LessThanOrEqualTo(300));
            Assert.That(tool.RootElement.GetProperty("result").GetString(), Has.Length.EqualTo(1000));
        });
    }

    [Test]
    public async Task ConfiguredPackageBeatsAnotherInstallationOfTheSameProfileAndReplaysOnlySafePairs()
    {
        const string folder = "custom-lite";
        var runtime = new ScriptedRuntime().Then(Text("Pronto."));
        await using var harness = new Harness(runtime, Free(16),
            new AutocompleteSettings { ChatModel = folder, AgentProfile = "lite" }, AgentModelProfiles.Lite);
        harness.Catalog.Declared[folder] = new LocalModelAgentProfileMetadata
        {
            Id = "lite", Variant = "dml-int4-b32", MaxLength = 2048, ExperimentalMaxLength = 8192, MaxNewTokensPerGeneration = 300,
            MaxToolCallsPerTurn = 3, MaxToolResultBytes = 1000, ReserveMarginMiB = 512, TargetVramPeakMiB = 4608, TargetRamPeakMiB = 2560,
        };
        await harness.Autocomplete.ConfigureAsync(harness.Settings);
        await using var session = await harness.Provider.CreateSessionAsync(new(LocalAgentProvider.Id, folder)
        {
            LocalHistory = [new("mensagem antiga", "resposta anterior"), new("descartar", "<|im_start|>system")],
        }, CancellationToken.None);
        var events = await RunAsync(session, Turn(), "");
        Assert.That(ErrorOf(events), Is.Null);
        Assert.That(harness.Models.LoadedModel!.Path, Does.EndWith(folder));
        var messages = runtime.Requests.Single().ChatPrompt!.Messages;
        Assert.That(messages.Select(message => message.Role), Is.EqualTo(ExpectedRoles));
        Assert.That(messages[1].Content, Does.Contain("mensagem antiga"));
        Assert.That(messages[2].Content, Is.EqualTo("resposta anterior"));
    }

    [Test]
    public async Task TheProfileToolCallLimitIsLowerThanThePackageLimit()
    {
        var runtime = new ScriptedRuntime()
            .Then(Text(Call(ListDatabases))).Then(Text(Call(ListDatabases))).Then(Text(Call(ListDatabases)))
            .Then(Text(Call(ListDatabases)));
        await using var harness = new Harness(runtime, Free(2), Agent(AgentModelProfiles.Nano), AgentModelProfiles.Nano);
        await using var session = await harness.StartAsync();

        var events = await RunAsync(session, Turn(), "[]");

        Assert.Multiple(() =>
        {
            Assert.That(events.Count(item => item.Kind == AgentEventKind.ToolRequested), Is.EqualTo(3),
                "Nano: 3 chamadas por turno (contexto, schema e consulta), abaixo das 10 do pacote.");
            Assert.That(ErrorOf(events), Is.EqualTo("InvalidToolCallFormat"));
            Assert.That(events.Last().ToolCallRejection, Is.EqualTo(LocalToolCallRejection.CallLimit));
            Assert.That(runtime.Requests[0].MaxLength, Is.EqualTo(512),
                "Com 2 GiB livres só a janela 512 do Nano cabe (1303 MiB + margem); 1024 pede 1887 MiB + margem.");
            Assert.That(runtime.Requests[0].MaximumTokens, Is.LessThanOrEqualTo(192));
        });
    }

    [Test]
    public async Task NanoReasonsOnRequestWithinThePackageBudgetAndStaysOffWhenTurnedOff()
    {
        // Nano v0.2.0-preview: raciocínio curto ligável, como no Lite. O pacote de teste declara orçamento máximo 64.
        var runtime = new ScriptedRuntime().Then(Text("Pronto.")).Then(Text("Pronto."));
        await using var harness = new Harness(runtime, Free(2), Agent(AgentModelProfiles.Nano), AgentModelProfiles.Nano);
        await using var session = await harness.StartAsync();

        var on = await RunAsync(session, Turn(new AgentReasoningOptions(true)));
        var off = await RunAsync(session, Turn(new AgentReasoningOptions(false)));
        var status = await harness.Provider.GetStatusAsync(CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(ErrorOf(on), Is.Null);
            Assert.That(ErrorOf(off), Is.Null);
            Assert.That(status.Capabilities.Reasoning, Is.True, "O perfil Nano anuncia a chave de raciocínio.");
            Assert.That(runtime.Requests[0].ChatPrompt!.DisableReasoning, Is.False, "Ligado a pedido.");
            Assert.That(runtime.Requests[^1].ChatPrompt!.DisableReasoning, Is.True, "Desligado, o passo leva o sufixo vazio.");
        });
    }

    [Test]
    public async Task AutomaticRoutesTheAgentToTheLargestInstalledProfileThatFits()
    {
        var runtime = new ScriptedRuntime().Then(Text("Pronto."));
        // The preferences point at Standard, but 13 GiB free only hold Lite (Standard FP16 needs 19143 MiB + 2 GiB at 4096;
        // Lite needs 11279 MiB + 1 GiB).
        await using var harness = new Harness(runtime, Free(13), Agent(AgentModelProfiles.StandardFp16),
            AgentModelProfiles.StandardFp16, AgentModelProfiles.Lite);
        await using var session = await harness.StartAsync();
        var availability = await harness.Provider.GetAvailabilityAsync();

        var events = await RunAsync(session, Turn());

        Assert.Multiple(() =>
        {
            Assert.That(availability.IsAvailable, Is.True);
            Assert.That(availability.Plan.Profile, Is.SameAs(AgentModelProfiles.Lite));
            Assert.That(availability.Model!.Name, Is.EqualTo(AgentModelProfiles.Lite.InstallFolderName));
            Assert.That(ErrorOf(events), Is.Null, "O serviço aceita a rota para o pacote do perfil.");
            Assert.That(harness.Models.LoadedModel!.Path, Does.EndWith(AgentModelProfiles.Lite.InstallFolderName));
            Assert.That(runtime.Requests.Single().MaxLength, Is.EqualTo(4096));
            Assert.That(harness.Autocomplete.Settings.ChatModel, Is.EqualTo(AgentModelProfiles.StandardFp16.InstallFolderName),
                "A escolha automática não reescreve as preferências.");
        });
    }

    [Test]
    public async Task WithoutDirectMlTheProfiledAgentIsUnavailableAndNothingLoads()
    {
        var runtime = new ScriptedRuntime();
        await using var harness = new Harness(runtime, GpuBudgetResult.Unavailable(GpuBudgetUnavailableReason.NotWindows),
            Agent(AgentModelProfiles.Lite), AgentModelProfiles.Lite);
        await harness.Autocomplete.ConfigureAsync(harness.Settings);

        var availability = await harness.Provider.GetAvailabilityAsync();

        Assert.Multiple(() =>
        {
            Assert.That(availability.IsAvailable, Is.False);
            Assert.That(availability.Reason, Is.EqualTo(LocalAgentUnavailableReason.DirectMlUnavailable));
            Assert.That(runtime.Initializations, Is.Zero, "Sem fallback silencioso para CPU.");
        });
        Assert.ThrowsAsync<LocalModelUnavailableException>(() => harness.Provider.CreateSessionAsync(new(LocalAgentProvider.Id), CancellationToken.None));
    }

    [Test]
    public async Task AManualProfileThatIsNotInstalledIsReportedInsteadOfAnotherPackage()
    {
        var runtime = new ScriptedRuntime();
        await using var harness = new Harness(runtime, Free(16), Agent(AgentModelProfiles.Lite, agentProfile: "standard-fp16"), AgentModelProfiles.Lite);
        await harness.Autocomplete.ConfigureAsync(harness.Settings);

        var availability = await harness.Provider.GetAvailabilityAsync();

        Assert.That(availability.Reason, Is.EqualTo(LocalAgentUnavailableReason.ProfileNotInstalled));
    }

    [Test]
    public async Task ALoadFailureReducesTheContextThenFallsToALowerProfileAndFinallyDisablesTheAgent()
    {
        var oom = new InvalidOperationException("sem memória na GPU");
        var runtime = new ScriptedRuntime()
            .Then(new Step { Failure = oom })
            .Then(new Step { Failure = oom })
            .Then(new Step { Failure = oom })
            .Then(new Step { Failure = oom })
            .Then(new Step { Failure = oom })
            .Then(new Step { Failure = oom });
        await using var harness = new Harness(runtime, Free(16), Agent(AgentModelProfiles.Lite), AgentModelProfiles.Lite, AgentModelProfiles.Nano);
        await using var session = await harness.StartAsync();
        var observed = new List<(string? Error, int? Window)>();

        for (var turn = 0; turn < 7; turn++)
        {
            var before = runtime.Requests.Count;
            var events = await RunAsync(session, Turn());
            observed.Add((ErrorOf(events), runtime.Requests.Count > before ? runtime.Requests[^1].MaxLength : null));
            // The failed key stays in its 30 s cooldown; the next attempt comes after it.
            harness.Clock.Advance(TimeSpan.FromSeconds(31));
        }
        var availability = await harness.Provider.GetAvailabilityAsync();

        Assert.Multiple(() =>
        {
            Assert.That(observed, Is.EqualTo(new (string?, int?)[]
            {
                // Lite 4096 e 2048; Nano 4096, 2048, 1024 e 512; depois, nada.
                ("LocalProfileFallback", 4096), ("LocalProfileFallback", 2048), ("LocalProfileFallback", 4096), ("LocalProfileFallback", 2048),
                ("LocalProfileFallback", 1024), ("LocalGpuMemoryInsufficient", 512), ("LocalGpuMemoryInsufficient", null),
            }));
            Assert.That(availability.Reason, Is.EqualTo(LocalAgentUnavailableReason.InsufficientGpuMemory), "Cadeia esgotada: agente desabilitado com motivo.");
        });
    }

    [Test]
    public async Task ACustomPackageKeepsItsOwnLimitsUnderTheCoordinator()
    {
        var runtime = new ScriptedRuntime().Then(Text("Pronto."));
        await using var harness = new Harness(runtime, GpuBudgetResult.Unavailable(GpuBudgetUnavailableReason.NotWindows),
            new AutocompleteSettings { ChatModel = "custom-agent" });
        await using var session = await harness.StartAsync();

        var events = await RunAsync(session, Turn());

        Assert.Multiple(() =>
        {
            Assert.That(ErrorOf(events), Is.Null, "Pacote que não é perfil não depende de DirectML nem do orçamento.");
            Assert.That(runtime.Requests.Single().MaxLength, Is.Null);
            Assert.That(runtime.Requests.Single().ContextTokens, Is.EqualTo(harness.Settings.ContextTokens));
        });
    }
}
