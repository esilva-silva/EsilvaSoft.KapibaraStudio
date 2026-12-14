using EsilvaSoft.KapibaraStudio.Infrastructure.LocalAi;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;
using EsilvaSoft.KapibaraStudio.Infrastructure;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;
using EsilvaSoft.KapibaraStudio.Testing;
using System.Text.Json;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

[TestFixture]
public sealed class AutocompleteSettingsViewModelTests
{
    private static readonly string[] AutocompletePackages = ["nano-fim", "so-autocomplete"];
    private static readonly string[] AgentPackages = ["nano-fim", "agent-qwen3"];

    [Test]
    public void IdleTimeoutDefaultsMigratesAndRoundTripsThroughPreferences()
    {
        var legacy = JsonSerializer.Deserialize<AutocompleteSettings>("{}")!;
        Assert.That(legacy.ModelIdleTimeoutMinutes, Is.EqualTo(10));
        var preferences = new AutocompleteSettingsViewModel(new CompletionServiceFake(), null, _ => Task.CompletedTask);
        preferences.Load(legacy);
        preferences.ModelIdleTimeoutMinutes = 25;
        var restored = JsonSerializer.Deserialize<AutocompleteSettings>(JsonSerializer.Serialize(preferences.Snapshot()))!;
        Assert.That(restored.ModelIdleTimeoutMinutes, Is.EqualTo(25));
        foreach (var invalid in new[] { 0m, 1441m, 1.5m })
        {
            preferences.ModelIdleTimeoutMinutes = invalid;
            Assert.Throws<ArgumentException>(() => preferences.Snapshot());
        }
    }

    [Test]
    public void LocalAiContextConsentIsOptInAndInputJsonRequiresSeparateOptIn()
    {
        var preferences = new AutocompleteSettingsViewModel(new CompletionServiceFake(), catalog: null, save: _ => Task.CompletedTask);
        var defaults = new AutocompleteSettings();
        preferences.Load(defaults);

        Assert.That(defaults.LocalAiContextEnabled, Is.False);
        Assert.That(defaults.IncludeInputJsonInLocalAiContext, Is.False);
        Assert.That(preferences.Snapshot().LocalAiContextEnabled, Is.False);
        Assert.That(preferences.Snapshot().IncludeInputJsonInLocalAiContext, Is.False);

        preferences.LocalAiContextEnabled = true;
        preferences.IncludeInputJsonInLocalAiContext = true;
        var optedIn = preferences.Snapshot();
        Assert.That(optedIn.LocalAiContextEnabled, Is.True);
        Assert.That(optedIn.IncludeInputJsonInLocalAiContext, Is.True);
        var restored = JsonSerializer.Deserialize<AutocompleteSettings>(JsonSerializer.Serialize(optedIn));
        Assert.That(restored, Is.EqualTo(optedIn));
    }

    [Test]
    public async Task LocalAgentModelSelectionIsIndependentAndEmptyFollowsAutocomplete()
    {
        // O autocomplete escolhido é FIM com chat, então também serve ao agente e pode ser seguido.
        var catalog = new ManyModelsCatalog(
            Package("autocomplete-small", LocalModelCapabilities.Autocomplete | LocalModelCapabilities.Chat | LocalModelCapabilities.Fim));
        var preferences = new AutocompleteSettingsViewModel(new CompletionServiceFake(), catalog, save: _ => Task.CompletedTask);
        preferences.Load(new() { SelectedModel = "autocomplete-small", ChatModel = "agent-qwen" });
        await preferences.RefreshModelsCommand.ExecuteAsync(null);

        Assert.That(preferences.ChatModel, Is.EqualTo("agent-qwen"));
        Assert.That(preferences.Snapshot().ChatModel, Is.EqualTo("agent-qwen"));

        preferences.UseAutocompleteModelForAgentCommand.Execute(null);
        Assert.That(preferences.ChatModel, Is.Empty);
        Assert.That(preferences.Snapshot().ChatModel, Is.Empty);

        preferences.ChatModel = "agent-qwen";
        preferences.Load(preferences.Snapshot());
        Assert.That(preferences.ChatModel, Is.EqualTo("agent-qwen"));
    }

    private sealed class ManyModelsCatalog(params LocalModelDefinition[] models) : ILocalModelCatalog
    {
        public string DefaultDirectory => "models";
        public Task<IReadOnlyList<LocalModelValidation>> DiscoverAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<LocalModelValidation>>(
                [.. models.Select(model => new LocalModelValidation(model, new(LocalModelState.Available, "available")))]);
        public Task<LocalModelValidation> ValidateAsync(string path, CancellationToken cancellationToken = default) =>
            Task.FromResult(new LocalModelValidation(models.FirstOrDefault(model => model.Path == path),
                new(LocalModelState.Available, "available")));
    }

    private static LocalModelDefinition Package(string folder, LocalModelCapabilities capabilities, string? agentContract = null,
        bool agentBlock = false) =>
        new(folder, folder, Path.Combine("models", folder), agentBlock ? "Qwen3" : "Qwen2.5-Coder")
        {
            Capabilities = capabilities,
            PromptFormat = agentBlock ? LocalModelPromptFormats.Qwen3ChatMlTools : LocalModelPromptFormats.QwenFim,
            Metadata = new LocalModelMetadata
            {
                AgentContract = agentContract,
                Agent = agentBlock ? new("qwen3-chatml-tools-v1", "chat_template.jinja", "qwen-hermes-json", "kapibara-tools-2026-10", 12, 6144, null) : null,
            },
        };

    [Test]
    public async Task EachRoleListsOnlyThePackagesThatCanServeIt()
    {
        const LocalModelCapabilities agentOnly = LocalModelCapabilities.Chat | LocalModelCapabilities.Agent | LocalModelCapabilities.Tools;
        var catalog = new ManyModelsCatalog(
            Package("nano-fim", LocalModelCapabilities.Autocomplete | LocalModelCapabilities.Chat | LocalModelCapabilities.Fim),
            Package("agent-qwen3", agentOnly, "local-agent-qwen3-v1", agentBlock: true),
            Package("agent-futuro", agentOnly, "local-agent-qwen3-v9", agentBlock: true),
            Package("agent-sem-bloco", agentOnly),
            Package("so-autocomplete", LocalModelCapabilities.Autocomplete | LocalModelCapabilities.Fim),
            Package("embeddings", LocalModelCapabilities.Embeddings));
        var preferences = new AutocompleteSettingsViewModel(new CompletionServiceFake(), catalog, save: _ => Task.CompletedTask);
        preferences.Load(new());

        await preferences.RefreshModelsCommand.ExecuteAsync(null);

        Assert.Multiple(() =>
        {
            Assert.That(preferences.Models.Select(option => option.Reference), Is.EquivalentTo(AutocompletePackages),
                "Pacote só de agente ou de embeddings não é oferecido ao autocomplete.");
            Assert.That(preferences.AgentModels.Select(option => option.Reference), Is.EquivalentTo(AgentPackages),
                "O agente lista pacotes de agente com contrato conhecido e pacotes FIM com chat; contrato desconhecido, bloco ausente e autocomplete puro ficam fora.");
        });
    }

    [Test]
    public async Task DownloadedAgentOnlyPackageBecomesTheAgentModelAndKeepsTheAutocompleteChoice()
    {
        const string agentFolder = "KapiCoder-Mongo-Agent-ONNX-dml-fp16";
        var catalog = new ManyModelsCatalog(
            Package("nano-fim", LocalModelCapabilities.Autocomplete | LocalModelCapabilities.Chat | LocalModelCapabilities.Fim),
            Package(agentFolder, LocalModelCapabilities.Chat | LocalModelCapabilities.Agent | LocalModelCapabilities.Tools | LocalModelCapabilities.Reasoning,
                "local-agent-qwen3-v1", agentBlock: true));
        var remote = new AgentDownloadFake(agentFolder);
        var preferences = new AutocompleteSettingsViewModel(new CompletionServiceFake(), catalog, save: _ => Task.CompletedTask, remote: remote);
        preferences.Load(new() { SelectedModel = "nano-fim" });
        await preferences.RefreshModelsCommand.ExecuteAsync(null);
        await preferences.LoadRemoteModelsCommand.ExecuteAsync(null);
        preferences.ShowLegacyModels = true;
        preferences.SelectedRemoteModel = preferences.RemoteModels.Single();

        await preferences.DownloadModelCommand.ExecuteAsync(null);

        Assert.Multiple(() =>
        {
            Assert.That(remote.Downloads, Is.EqualTo(1));
            Assert.That(preferences.ChatModel, Is.EqualTo(agentFolder), "O pacote só de agente baixado vira o modelo do agente.");
            Assert.That(preferences.SelectedModelOption?.Reference, Is.EqualTo("nano-fim"), "A escolha do autocomplete não muda.");
            Assert.That(preferences.Models.Select(option => option.Reference), Does.Not.Contain(agentFolder));
            Assert.That(preferences.DownloadStatus, Does.Contain(agentFolder));
            Assert.That(preferences.Snapshot().ChatModel, Is.EqualTo(agentFolder));
        });
    }

    private sealed class AgentDownloadFake(string folder) : IRemoteModelSource
    {
        public int Downloads { get; private set; }
        public IReadOnlyList<Uri> RepositoryUrls => [new("https://huggingface.co/" + AgentModelPublications.Repository)];
        public Task<IReadOnlyList<RemoteModelVariant>> ListAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<RemoteModelVariant>>(
            [
                new(AgentModelPublications.Repository, AgentModelPublications.Revision, AgentModelPublications.Folder, folder, 9, "apache-2.0",
                    new("https://huggingface.co/" + AgentModelPublications.Repository), []) { Family = "KapiCoder-Mongo-Agent" }
            ]);
        public Task<string> DownloadAsync(RemoteModelVariant variant, string directory, IProgress<RemoteModelProgress>? progress = null,
            CancellationToken cancellationToken = default)
        {
            Downloads++;
            return Task.FromResult(Path.Combine(directory, variant.FolderName));
        }
    }

    [Test]
    public async Task ASavedChoiceOutsideTheRoleFilterStaysVisibleInsteadOfBeingDroppedSilently()
    {
        var catalog = new ManyModelsCatalog(
            Package("nano-fim", LocalModelCapabilities.Autocomplete | LocalModelCapabilities.Chat | LocalModelCapabilities.Fim),
            Package("so-autocomplete", LocalModelCapabilities.Autocomplete | LocalModelCapabilities.Fim));
        var preferences = new AutocompleteSettingsViewModel(new CompletionServiceFake(), catalog, save: _ => Task.CompletedTask);
        preferences.Load(new() { SelectedModel = "nano-fim", ChatModel = "so-autocomplete" });

        await preferences.RefreshModelsCommand.ExecuteAsync(null);

        Assert.Multiple(() =>
        {
            Assert.That(preferences.ChatModel, Is.EqualTo("so-autocomplete"), "A escolha salva não é trocada por outra.");
            Assert.That(preferences.AgentModels.Select(option => option.Reference), Does.Contain("so-autocomplete"));
            Assert.That(preferences.Snapshot().ChatModel, Is.EqualTo("so-autocomplete"));
        });
    }

    [Test]
    public async Task TheAgentFollowsTheAutocompleteModelOnlyWhenThatPackageServesTheAgent()
    {
        var catalog = new ManyModelsCatalog(
            Package("nano-fim", LocalModelCapabilities.Autocomplete | LocalModelCapabilities.Chat | LocalModelCapabilities.Fim),
            Package("so-autocomplete", LocalModelCapabilities.Autocomplete | LocalModelCapabilities.Fim),
            Package("agent-qwen3", LocalModelCapabilities.Chat | LocalModelCapabilities.Agent | LocalModelCapabilities.Tools,
                "local-agent-qwen3-v1", agentBlock: true));
        var preferences = new AutocompleteSettingsViewModel(new CompletionServiceFake(), catalog, save: _ => Task.CompletedTask);
        preferences.Load(new() { SelectedModel = "so-autocomplete", ChatModel = "agent-qwen3" });
        await preferences.RefreshModelsCommand.ExecuteAsync(null);

        Assert.Multiple(() =>
        {
            Assert.That(preferences.CanAgentFollowAutocomplete, Is.False, "Um pacote só de autocomplete não serve ao agente.");
            Assert.That(preferences.UseAutocompleteModelForAgentCommand.CanExecute(null), Is.False);
        });
        preferences.UseAutocompleteModelForAgentCommand.Execute(null);
        Assert.That(preferences.ChatModel, Is.EqualTo("agent-qwen3"), "A escolha do agente não é trocada por um pacote que não o serve.");

        var raised = 0;
        preferences.UseAutocompleteModelForAgentCommand.CanExecuteChanged += (_, _) => raised++;
        preferences.SelectedModelOption = preferences.Models.Single(option => option.Reference == "nano-fim");
        Assert.Multiple(() =>
        {
            Assert.That(raised, Is.Positive, "Trocar o autocomplete reavalia a opção.");
            Assert.That(preferences.CanAgentFollowAutocomplete, Is.True, "FIM com chat serve aos dois papéis.");
        });
        preferences.UseAutocompleteModelForAgentCommand.Execute(null);
        Assert.That(preferences.ChatModel, Is.Empty);
        Assert.That(preferences.Snapshot().ChatModel, Is.Empty);
    }

    [Test]
    public async Task ASavedFollowChoiceThatCannotServeTheAgentIsKeptAndExplained()
    {
        var catalog = new ManyModelsCatalog(
            Package("so-autocomplete", LocalModelCapabilities.Autocomplete | LocalModelCapabilities.Fim),
            Package("agent-qwen3", LocalModelCapabilities.Chat | LocalModelCapabilities.Agent | LocalModelCapabilities.Tools,
                "local-agent-qwen3-v1", agentBlock: true));
        var preferences = new AutocompleteSettingsViewModel(new CompletionServiceFake(), catalog, save: _ => Task.CompletedTask);
        preferences.Load(new() { SelectedModel = "so-autocomplete", ChatModel = "" });

        await preferences.RefreshModelsCommand.ExecuteAsync(null);

        Assert.Multiple(() =>
        {
            Assert.That(preferences.ChatModel, Is.Empty, "As preferências não escolhem outro modelo para o agente por conta própria.");
            Assert.That(preferences.Snapshot().ChatModel, Is.Empty);
            Assert.That(preferences.HasAgentModelWarning, Is.True);
            Assert.That(preferences.AgentModelWarning, Does.Contain("so-autocomplete"));
        });

        preferences.ChatEnabled = false;
        Assert.That(preferences.HasAgentModelWarning, Is.False, "Com o agente desligado, não há o que avisar.");
        preferences.ChatEnabled = true;
        preferences.ChatModel = "agent-qwen3";
        Assert.That(preferences.HasAgentModelWarning, Is.False, "Um modelo próprio do agente resolve o aviso.");
    }

    [Test]
    public async Task RefreshKeepsAnUnavailableSavedAgentModelVisible()
    {
        var preferences = new AutocompleteSettingsViewModel(new CompletionServiceFake(), new CompletionCatalogFake(),
            save: _ => Task.CompletedTask);
        preferences.Load(new() { ChatModel = "agent-qwen" });

        await preferences.RefreshModelsCommand.ExecuteAsync(null);

        var savedModel = preferences.AgentModels.Single(option => option.Reference == "agent-qwen");
        Assert.That(preferences.ChatModel, Is.EqualTo("agent-qwen"));
        Assert.That(savedModel.Validation?.Status.State, Is.EqualTo(LocalModelState.NotInstalled));
    }

    [Test]
    public async Task AiAutocompleteFlagIsExplicitAndLegacyInlineFlagsArePreserved()
    {
        AutocompleteSettings? saved = null;
        var preferences = new AutocompleteSettingsViewModel(new CompletionServiceFake(), catalog: null, settings => { saved = settings; return Task.CompletedTask; });
        preferences.Load(new() { InlineEnabled = false, InlineUseAi = true });
        Assert.That(preferences.AiCompletionEnabled, Is.True);

        preferences.AiCompletionEnabled = false;
        await preferences.ApplyCommand.ExecuteAsync(null);
        Assert.Multiple(() =>
        {
            Assert.That(saved!.AiCompletionEnabledValue, Is.False, "A escolha da tela é gravada como valor explícito.");
            Assert.That(saved.Mode, Is.EqualTo(AutocompleteMode.Automatic), "O modo legado não volta a ser escrito pela tela.");
            Assert.That((saved.InlineEnabledValue, saved.InlineUseAiValue), Is.EqualTo(((bool?)false, (bool?)true)),
                "Campos sem controle na tela continuam como estavam no documento.");
        });
        preferences.Load(saved!);
        Assert.That(preferences.AiCompletionEnabled, Is.False);
    }

    [Test]
    public async Task LegacyBasicModeMigratesToAiAndAgentOffWithoutReenablingThem()
    {
        AutocompleteSettings? saved = null;
        var preferences = new AutocompleteSettingsViewModel(new CompletionServiceFake(), catalog: null, settings => { saved = settings; return Task.CompletedTask; });
        preferences.Load(new() { Mode = AutocompleteMode.Basic, ChatEnabled = true });
        Assert.That((preferences.AiCompletionEnabled, preferences.ChatEnabled), Is.EqualTo((false, false)));

        await preferences.ApplyCommand.ExecuteAsync(null);
        Assert.Multiple(() =>
        {
            Assert.That(saved!.Mode, Is.EqualTo(AutocompleteMode.Automatic));
            Assert.That(saved.AiCompletionEnabled, Is.False);
            Assert.That(saved.LocalAgentEnabled, Is.False, "Salvar a tela não liga o agente que o modo Básico desligava.");
        });
    }

    [Test]
    public async Task CompletionListPreferencesRoundTrip()
    {
        AutocompleteSettings? saved = null;
        var preferences = new AutocompleteSettingsViewModel(new CompletionServiceFake(), catalog: null, settings => { saved = settings; return Task.CompletedTask; });
        preferences.Load(new() { CompletionAutoOpenOnTrigger = true, CompletionEnterAccepts = false });
        Assert.That((preferences.CompletionAutoOpenOnTrigger, preferences.CompletionEnterAccepts), Is.EqualTo((true, false)));
        await preferences.ApplyCommand.ExecuteAsync(null);
        Assert.That((saved!.CompletionAutoOpenOnTrigger, saved.CompletionEnterAccepts), Is.EqualTo((true, false)));
    }

    [Test]
    public void ManualHardwareProfileDrivesSuggestionsAndPersistsAsAdditiveJson()
    {
        var preferences = new AutocompleteSettingsViewModel(new CompletionServiceFake(), catalog: null, settings => Task.CompletedTask);
        preferences.Load(new());
        preferences.HardwareProfileVendor = "AMD";
        preferences.HardwareProfileName = "Radeon RX 7800 XT";
        preferences.HardwareProfileMemoryGiB = "16";
        preferences.AddHardwareProfileCommand.Execute(null);

        Assert.That(preferences.SelectedHardwareProfile!.TierLabel, Is.EqualTo("Alto"));
        Assert.That(preferences.ContextTokenSuggestions, Does.Contain("4096"));
        Assert.That(preferences.ContextTokenSuggestions, Has.None.Contains("."));
        var snapshot = preferences.Snapshot();
        Assert.That(snapshot.HardwareProfilesJson, Does.Contain("Radeon RX 7800 XT"));

        preferences.Load(snapshot);
        Assert.That(preferences.SelectedHardwareProfile!.Name, Is.EqualTo("Radeon RX 7800 XT"));
    }

    /// <summary>
    /// O orçamento recomendado pelo pacote é o do tier do modelo (alunos cursor-in-call: Nano 4k/64, Small 8k/128,
    /// Big 16k/128) e vence o palpite do tier de hardware, que num perfil de 16 GiB pararia em 4096. A janela do modelo
    /// continua limitando, e a sugestão do pacote aparece na lista mesmo acima do palpite de memória.
    /// </summary>
    [TestCase(4096, 64)]
    [TestCase(8192, 128)]
    [TestCase(16384, 128)]
    public void ThePackageTierBudgetWinsOverTheHardwareGuess(int context, int completion)
    {
        var preferences = new AutocompleteSettingsViewModel(new CompletionServiceFake(), catalog: null, settings => Task.CompletedTask);
        preferences.Load(new());
        preferences.HardwareProfileVendor = "AMD";
        preferences.HardwareProfileName = "Radeon RX 7800 XT";
        preferences.HardwareProfileMemoryGiB = "16";
        preferences.AddHardwareProfileCommand.Execute(null);

        preferences.SelectedModelOption = TierModel(context, completion, contextLength: 32768);

        var snapshot = preferences.Snapshot();
        Assert.Multiple(() =>
        {
            Assert.That((snapshot.ContextTokens, snapshot.MaximumCompletionTokens), Is.EqualTo((context, completion)));
            Assert.That(preferences.HasTokenBudgetError, Is.False);
            Assert.That(preferences.ContextTokenSuggestions, Does.Contain(context.ToString(System.Globalization.CultureInfo.InvariantCulture)));
        });
    }

    /// <summary>Um pacote que recomenda mais do que a própria janela comporta é cortado pela janela.</summary>
    [Test]
    public void ThePackageTierBudgetIsStillBoundedByTheModelWindow()
    {
        var preferences = new AutocompleteSettingsViewModel(new CompletionServiceFake(), catalog: null, settings => Task.CompletedTask);
        preferences.Load(new());
        preferences.HardwareProfileVendor = "AMD";
        preferences.HardwareProfileName = "Radeon RX 7800 XT";
        preferences.HardwareProfileMemoryGiB = "16";
        preferences.AddHardwareProfileCommand.Execute(null);

        preferences.SelectedModelOption = TierModel(16384, 128, contextLength: 8192);

        var snapshot = preferences.Snapshot();
        Assert.That(snapshot.ContextTokens + snapshot.MaximumCompletionTokens + AutocompleteTokenBudget.PromptOverheadTokens,
            Is.LessThanOrEqualTo(8192));
        Assert.That(preferences.HasTokenBudgetError, Is.False);
    }

    private static LocalModelOption TierModel(int context, int completion, int contextLength) =>
        new("kapicoder-tier", true, new LocalModelValidation(
            new LocalModelDefinition("kapicoder-tier", "KapiCoder", "models/kapicoder-tier", "Qwen2.5-Coder")
            {
                ContextLength = contextLength, AutocompleteMaximumTokens = 256,
                Metadata = new LocalModelMetadata { RecommendedContextTokens = context, RecommendedCompletionTokens = completion }
            },
            new LocalModelStatus(LocalModelState.Ready, "pronto")));

    [Test]
    public void FreeTypedBudgetsRejectAnInvalidCombinedWindow()
    {
        var preferences = new AutocompleteSettingsViewModel(new CompletionServiceFake(), catalog: null, settings => Task.CompletedTask);
        preferences.Load(new());
        preferences.ContextTokensText = "8192";
        preferences.MaximumTokensText = "256";

        Assert.That(preferences.HasTokenBudgetError, Is.True);
        Assert.Throws<ArgumentException>(() => preferences.Snapshot());
    }

    [TestCase("8.192")]
    [TestCase("8,192")]
    public void TokenEditorsRejectCultureSpecificGrouping(string text)
    {
        var preferences = new AutocompleteSettingsViewModel(new CompletionServiceFake(), catalog: null, settings => Task.CompletedTask);
        preferences.Load(new());
        preferences.ContextTokensText = text;

        Assert.That(preferences.HasTokenBudgetError, Is.True);
        Assert.That(preferences.TokenBudgetWarning, Does.Contain("somente dígitos"));
        Assert.Throws<ArgumentException>(() => preferences.Snapshot());
    }

    [Test]
    public void EditableBudgetTextIsCommittedToTheSavedSettings()
    {
        var preferences = new AutocompleteSettingsViewModel(new CompletionServiceFake(), catalog: null, settings => Task.CompletedTask);
        preferences.Load(new());
        preferences.ContextTokensText = "4096";
        preferences.MaximumTokensText = "64";

        var snapshot = preferences.Snapshot();

        Assert.That((snapshot.ContextTokens, snapshot.MaximumCompletionTokens), Is.EqualTo((4096, 64)));
        Assert.That(preferences.HasTokenBudgetError, Is.False);
    }

    [Test]
    public async Task TestCommandShowsTokenValidationInsteadOfHidingIt()
    {
        var preferences = new AutocompleteSettingsViewModel(new CompletionServiceFake(), catalog: null, settings => Task.CompletedTask);
        preferences.Load(new());
        preferences.MaximumTokensText = "";

        await preferences.TestCommand.ExecuteAsync(null);

        Assert.That(preferences.OperationStatus, Does.Contain("Tokens gerados"));
    }

    [Test]
    public void TokenBudgetsSurviveSettingsJsonRoundTrip()
    {
        var original = new AutocompleteSettings { ContextTokens = 3072, MaximumCompletionTokens = 77 };
        var json = JsonSerializer.Serialize(original);
        var restored = JsonSerializer.Deserialize<AutocompleteSettings>(json);

        Assert.That(restored, Is.Not.Null);
        Assert.That((restored!.ContextTokens, restored.MaximumCompletionTokens), Is.EqualTo((3072, 77)));
    }
}
