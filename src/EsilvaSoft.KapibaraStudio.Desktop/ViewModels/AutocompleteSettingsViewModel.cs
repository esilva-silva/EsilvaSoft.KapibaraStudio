using EsilvaSoft.KapibaraStudio.LocalAi.Core;
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

public sealed partial class AutocompleteSettingsViewModel(IAutocompleteService service, ILocalModelCatalog? catalog,
    Func<AutocompleteSettings, Task> save, ILocalAiModelService? models = null, IRemoteModelSource? remote = null,
    IApplicationOperationService? operations = null, IModelDirectoryService? directories = null,
    ILocalDirectoryLauncher? directoryLauncher = null) : ObservableObject
{
    private static string T(string key) => LocalizationViewModel.Current.Resolve(key);
    private static string F(string key, params object?[] args) => LocalizationViewModel.Current.Format(key, args);
    private static readonly StringComparison PathComparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
    private readonly IRemoteModelSource? _remote = ConfigureLocalization(remote);
    private readonly IApplicationOperationService? _operations = operations;
    private IReadOnlyList<AiHardwareDevice> _hardware = [];
    private AiExecutionProvider _executionProvider;
    private string _chatModel = "";
    private bool _loading;
    private AutocompleteSettings _loaded = new();
    private long _refreshGeneration;

    private readonly ILocalAiModelService? _localizedModels = ConfigureLocalization(models);
    private readonly ILocalModelCatalog? _localizedCatalog = ConfigureLocalization(catalog);

    private static ILocalAiModelService? ConfigureLocalization(ILocalAiModelService? value)
    {
        value?.SetLocalization(LocalizationViewModel.Current.Resolve);
        return value;
    }

    private static ILocalModelCatalog? ConfigureLocalization(ILocalModelCatalog? value)
    {
        value?.SetLocalization(LocalizationViewModel.Current.Resolve);
        return value;
    }

    private static IRemoteModelSource? ConfigureLocalization(IRemoteModelSource? value)
    {
        value?.SetLocalization(LocalizationViewModel.Current.Resolve);
        return value;
    }

    public ObservableCollection<HardwareOption> HardwareOptions { get; } = CreateHardwareOptions();
    public ObservableCollection<LocalModelOption> Models { get; } = [];
    public ObservableCollection<LocalModelOption> AgentModels { get; } = [];
    /// <summary>Optional separate model folder for the local agent; empty follows the autocomplete model.</summary>
    public string ChatModel
    {
        get => _chatModel;
        set { if (!_loading) SetProperty(ref _chatModel, value ?? ""); }
    }
    public string DefaultDirectory => catalog?.DefaultDirectory ?? models?.DefaultDirectory ?? "";
    public string EffectiveModelDirectory => string.IsNullOrWhiteSpace(ModelDirectory) ? DefaultDirectory : ModelDirectory.Trim();
    public bool HasModelDetails => ModelDetails.Length > 0;
    public bool HasModelDiagnostics => ModelDiagnostics.Length > 0;
    public bool HasTestReport => TestReport.Length > 0;

    private static ObservableCollection<HardwareOption> CreateHardwareOptions() =>
    [
        new(AiAccelerationMode.Auto, T("hardwareAuto")), new(AiAccelerationMode.Cpu, "CPU"),
        new(AiAccelerationMode.Gpu, "GPU"), new(AiAccelerationMode.Npu, "NPU")
    ];

    [ObservableProperty] private bool _enabled = true;
    /// <summary>Autocomplete com IA (<c>Ctrl+;</c>), independente do autocomplete normal (<see cref="Enabled"/>).</summary>
    [ObservableProperty] private bool _aiCompletionEnabled = true;
    [ObservableProperty] private int _hardwareIndex;
    [ObservableProperty, NotifyPropertyChangedFor(nameof(EffectiveModelDirectory))] private string _modelDirectory = "";
    /// <summary>External model folder; setting it selects that folder.</summary>
    [ObservableProperty] private string _modelPath = "";
    [ObservableProperty] private LocalModelOption? _selectedModelOption;
    [ObservableProperty] private bool _chatEnabled = true;
    // No UI and no consumer since the per-tab assistant was removed (ADR-055): carried through unchanged so saving
    // preferences never rewrites the persisted opt-ins until the product decision is recorded.
    [ObservableProperty] private bool _localAiContextEnabled;
    [ObservableProperty] private bool _includeInputJsonInLocalAiContext;
    [ObservableProperty] private int _contextTokens = 2048;
    [ObservableProperty] private int _maximumTokens = 32;
    [ObservableProperty] private decimal _modelIdleTimeoutMinutes = 10;
    [ObservableProperty] private int _delayMilliseconds = 150;
    [ObservableProperty] private bool _useDictionary = true;
    [ObservableProperty] private bool _useInputPanelContext = true;
    [ObservableProperty] private bool _useResultPanelContext = true;
    [ObservableProperty] private bool _useEditorContext = true;
    [ObservableProperty] private bool _incrementalTab = true;
    [ObservableProperty] private bool _completionAutoOpenOnTrigger;
    [ObservableProperty] private bool _completionEnterAccepts = true;
    [ObservableProperty, NotifyPropertyChangedFor(nameof(HasModelDetails))] private string _modelDetails = "";
    [ObservableProperty, NotifyPropertyChangedFor(nameof(HasModelDiagnostics))] private string _modelDiagnostics = "";
    [ObservableProperty] private string _detectedHardware = T("modelHardwareNotQueried");
    [ObservableProperty, NotifyPropertyChangedFor(nameof(HasTestReport))] private string _testReport = "";
    [ObservableProperty] private string _status = T("noModelBasicAvailable");
    [ObservableProperty] private string _operationStatus = "";
    [ObservableProperty] private bool _isBusy;

    partial void OnHardwareIndexChanged(int value)
    {
        RefreshStatus();
        RefreshTokenBudget();
    }

    /// <summary>Reassigns properties without the change being mistaken for a fresh user choice.</summary>
    private void SetEffectiveWhileLoading(Action assign)
    {
        var wasLoading = _loading;
        _loading = true;
        try { assign(); } finally { _loading = wasLoading; }
    }

    partial void OnModelPathChanged(string value)
    {
        if (_loading || string.IsNullOrWhiteSpace(value)) return;
        var path = value.Trim();
        if (SelectedModelOption is { IsExternal: true } current && current.Reference == path) return;
        SelectedModelOption = Models.FirstOrDefault(option => option.IsExternal && option.Reference == path) ?? Add(new(path, true));
    }

    partial void OnSelectedModelOptionChanged(LocalModelOption? value)
    {
        UpdateModelDetails();
        RefreshStatus();
        // A deliberate choice applies the model's recommended budgets; loading saved preferences never overrides them.
        if (!_loading && value?.Model?.Metadata is { } metadata)
        {
            if (metadata.RecommendedContextTokens is { } context) ContextTokens = context;
            if (metadata.RecommendedCompletionTokens is { } completion) MaximumTokens = completion;
        }
        ApplyRecommendedBudget();
        RefreshTokenBudget();
    }

    public void Load(AutocompleteSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        _loaded = settings;
        _loading = true;
        try
        {
            Enabled = settings.Enabled; AiCompletionEnabled = settings.AiCompletionEnabled; HardwareIndex = (int)settings.Acceleration;
            ContextTokens = settings.ContextTokens; MaximumTokens = settings.MaximumCompletionTokens;
            ModelIdleTimeoutMinutes = settings.ModelIdleTimeoutMinutes;
            DelayMilliseconds = settings.DelayMilliseconds; _executionProvider = settings.ExecutionProvider;
            UseDictionary = settings.UseDictionary; UseInputPanelContext = settings.UseInputPanelContext;
            UseResultPanelContext = settings.UseResultPanelContext; UseEditorContext = settings.UseEditorContext;
            // O modo legado Basic desligava também o agente; a tela não mostra mais o modo, então o reflete na caixa.
            IncrementalTab = settings.IncrementalTab; ChatEnabled = settings.LocalAgentEnabled;
            LocalAiContextEnabled = settings.LocalAiContextEnabled; _chatModel = settings.ChatModel;
            OnPropertyChanged(nameof(ChatModel));
            IncludeInputJsonInLocalAiContext = settings.IncludeInputJsonInLocalAiContext;
            CompletionAutoOpenOnTrigger = settings.CompletionAutoOpenOnTrigger; CompletionEnterAccepts = settings.CompletionEnterAccepts;
            ModelDirectory = settings.ModelDirectory; ModelPath = settings.ModelPath;
            Models.Clear();
            SelectedModelOption = settings.SelectedModel.Length > 0 ? Add(new(settings.SelectedModel, false))
                : !string.IsNullOrWhiteSpace(settings.ModelPath) ? Add(new(settings.ModelPath.Trim(), true)) : null;
            AgentModels.Clear();
            if (_chatModel.Length > 0) AgentModels.Add(new LocalModelOption(_chatModel, false));
            TestReport = "";
            LoadBudgetSettings(settings);
            LoadAgentProfile(settings);
            RefreshDewDevices(settings.DewDevice);
        }
        finally { _loading = false; }
        BeginEditing();
        OperationStatus = "";
        UpdateModelDetails();
        OnPropertyChanged(nameof(ChatModel));
        RefreshStatus();
        RefreshTokenBudget();
    }

    public void RefreshStatus()
    {
        var hardware = Enum.IsDefined((AiAccelerationMode)HardwareIndex) ? (AiAccelerationMode)HardwareIndex : AiAccelerationMode.Auto;
        OnPropertyChanged(nameof(DewStatus));
        Status = LocalAiStatusFormatter.Format(service.Status, SelectedModelOption is { } option ? option.Model?.Name ?? option.FolderName : null, hardware, _hardware, LocalizationViewModel.Current.Resolve);
    }

    public AutocompleteSettings Snapshot()
    {
        CommitTokenEditors();
        RefreshTokenBudget();
        if (HasTokenBudgetError) throw new ArgumentException(TokenBudgetWarning);
        if (ModelIdleTimeoutMinutes < 1 || ModelIdleTimeoutMinutes > 1440 || decimal.Truncate(ModelIdleTimeoutMinutes) != ModelIdleTimeoutMinutes)
            throw new ArgumentException(T("modelIdleTimeoutHint"));
        if (AgentModelIdleTimeoutMinutes < 1 || AgentModelIdleTimeoutMinutes > 1440 || decimal.Truncate(AgentModelIdleTimeoutMinutes) != AgentModelIdleTimeoutMinutes)
            throw new ArgumentException(T("agentModelIdleTimeoutHint"));
        var option = SelectedModelOption;
        // Start from the loaded settings so fields without a control here (list flag, legacy inline flags) keep their
        // saved values. The legacy mode is written as Automatic: the AI and the agent now have their own explicit flags.
        return (_loaded with
        {
            Enabled = Enabled, AiCompletionEnabled = AiCompletionEnabled, Mode = AutocompleteMode.Automatic, Acceleration = (AiAccelerationMode)HardwareIndex,
            ModelDirectory = ModelDirectory.Trim(), SelectedModel = option is { IsExternal: false } ? option.Reference : "",
            ModelPath = option is { IsExternal: true } ? option.Reference : "", ChatModel = _chatModel, ChatEnabled = ChatEnabled,
            LocalAiContextEnabled = LocalAiContextEnabled,
            IncludeInputJsonInLocalAiContext = IncludeInputJsonInLocalAiContext,
            ContextTokens = ContextTokens, MaximumCompletionTokens = MaximumTokens,
            ModelIdleTimeoutMinutes = (int)ModelIdleTimeoutMinutes,
            AgentModelIdleTimeoutMinutes = (int)AgentModelIdleTimeoutMinutes, AgentProfile = SelectedAgentProfile?.Id ?? "", DewDevice = SelectedDewDevice?.Key ?? "",
            HardwareProfilesJson = SnapshotHardwareProfiles(),
            SelectedHardwareProfile = _hardwareProfileLocked ? SelectedHardwareProfile?.Name ?? "" : "",
            DelayMilliseconds = DelayMilliseconds, ExecutionProvider = _executionProvider,
            UseDictionary = UseDictionary, UseInputPanelContext = UseInputPanelContext,
            UseResultPanelContext = UseResultPanelContext, UseEditorContext = UseEditorContext, IncrementalTab = IncrementalTab,
            CompletionAutoOpenOnTrigger = CompletionAutoOpenOnTrigger, CompletionEnterAccepts = CompletionEnterAccepts
        }).Validate();
    }

    [RelayCommand(CanExecute = nameof(CanAgentFollowAutocomplete))]
    private void UseAutocompleteModelForAgent()
    {
        if (CanAgentFollowAutocomplete) ChatModel = "";
    }

    /// <summary>Scans the directory and detects hardware on the first visit to a local model or hardware page; the loaded model is not touched.</summary>
    public Task OpenedAsync() => Task.WhenAll(RefreshModelsCommand.ExecuteAsync(null), DetectHardwareCommand.ExecuteAsync(null));

    public void RefreshLanguage()
    {
        foreach (var option in Models) option.RefreshLanguage();
        foreach (var option in AgentModels) option.RefreshLanguage();
        foreach (var option in RemoteModels) option.RefreshLanguage();
        RefreshAgentProfileLanguage();
        RefreshHardwareLabels();
        OnPropertyChanged(nameof(HardwareProfileSummary));
        OnPropertyChanged(nameof(RemoteSourceNotice));
        OnPropertyChanged(nameof(RemoteModelDetails));
        UpdateModelDetails();
        RefreshStatus();
        RefreshTokenBudget();
        OnPropertyChanged(nameof(OperationStatus));
        OnPropertyChanged(nameof(DetectedHardware));
    }

    /// <summary>A folder directly inside the models directory is stored by name; any other folder stays external.</summary>
    public async Task SelectExternalModelAsync(string path)
    {
        string full;
        if (!Path.IsPathFullyQualified(path)) { OperationStatus = T("invalidModelPath"); return; }
        try { full = Path.TrimEndingDirectorySeparator(Path.GetFullPath(path)); }
        catch (Exception) { OperationStatus = T("invalidModelPath"); return; }
        var directory = EffectiveModelDirectory;
        if (directory.Length > 0 && Path.IsPathFullyQualified(directory) &&
            string.Equals(Path.GetDirectoryName(full), Path.TrimEndingDirectorySeparator(Path.GetFullPath(directory)), PathComparison))
        {
            var name = Path.GetFileName(full);
            SelectedModelOption = Models.FirstOrDefault(option => !option.IsExternal && string.Equals(option.Reference, name, PathComparison)) ?? Add(new(name, false));
            await RefreshModelsCommand.ExecuteAsync(null);
            return;
        }
        ModelPath = full;
        if (SelectedModelOption is not { IsExternal: true } external || Validate(full) is not { } validation) return;
        try
        {
            external.Validation = await validation;
            UpdateModelDetails();
            RefreshStatus();
            OperationStatus = external.Model is { } model ? F("externalModelValid", model.Name)
                : F("externalFolderInvalid", external.Validation.Status.Message);
        }
        catch (Exception) { OperationStatus = T("validateExternalFailed"); }
    }

    [RelayCommand]
    private async Task RefreshModelsAsync(CancellationToken cancellationToken)
    {
        if (catalog is null && models is null) return;
        var generation = ++_refreshGeneration;
        var directory = EffectiveModelDirectory;
        OperationStatus = F("searchingModels", directory);
        try
        {
            var found = await DiscoverPackagesAsync(directory, cancellationToken);
            var selected = SelectedModelOption;
            var external = selected is { IsExternal: true } && Validate(selected.Reference) is { } validation ? await validation : null;
            if (generation != _refreshGeneration) return;
            _loading = true;
            try
            {
                Models.Clear();
                // Cada lista só oferece o que o pacote declara saber fazer: um pacote só de agente não é escolhido para o
                // autocomplete e vice-versa. Uma escolha já salva continua visível mais abaixo, mesmo fora do filtro.
                foreach (var model in found.Where(candidate => candidate.Model is { } definition &&
                             definition.Capabilities.HasFlag(LocalModelCapabilities.Autocomplete)))
                    Models.Add(new(FolderOf(model.Path), false, model));
                AgentModels.Clear();
                foreach (var option in AgentPackages(found)) AgentModels.Add(option);
                if (_chatModel.Length > 0 && !AgentModels.Any(option => string.Equals(option.Reference, _chatModel, PathComparison)))
                {
                    var unavailable = found.FirstOrDefault(candidate => string.Equals(FolderOf(candidate.Path), _chatModel, PathComparison));
                    var chatValidation = unavailable ?? new LocalModelValidation(null,
                        new(LocalModelState.NotInstalled, F("modelNotFound", _chatModel, directory)))
                    { Path = Path.Combine(directory, _chatModel) };
                    AgentModels.Add(new LocalModelOption(_chatModel, false, chatValidation));
                }
                LocalModelOption? restored = null;
                if (selected is { IsExternal: true }) restored = Add(new(selected.Reference, true, external));
                else if (selected is not null)
                    restored = Models.FirstOrDefault(option => string.Equals(option.Reference, selected.Reference, PathComparison))
                        ?? Add(new(selected.Reference, false, found.FirstOrDefault(candidate => string.Equals(FolderOf(candidate.Path), selected.Reference, PathComparison))
                            ?? new LocalModelValidation(null, new(LocalModelState.NotInstalled, F("modelNotFound", selected.Reference, directory)))));
                SelectedModelOption = restored;
            }
            finally { _loading = false; }
            OnPropertyChanged(nameof(ChatModel));
            UpdateModelDetails();
            RefreshStatus();
            // Re-reading the catalog must not reset token edits.
            RefreshTokenBudget();
            var invalid = found.Where(candidate => candidate.Model is null).ToArray();
            ModelDiagnostics = invalid.Length == 0 ? string.Empty
                : F("ignoredFolders", string.Join("; ", invalid.Select(candidate => $"{FolderOf(candidate.Path)} — {LocalAiStatusFormatter.ValidityLabel(candidate.Validity, LocalizationViewModel.Current.Resolve)}")));
            OperationStatus = found.Count == 0 && directories?.Exists(directory) != true ? F("modelsDirectoryMissing", directory)
                : F("modelsFound", found.Count - invalid.Length) + (invalid.Length > 0 ? F("ignoredFoldersCount", invalid.Length) : ".");
        }
        catch (OperationCanceledException) { }
        catch (Exception) { OperationStatus = T("readModelsFailed"); }
    }

    private string? _hardwareStateKey = "modelHardwareNotQueried";

    private void RefreshHardwareLabels()
    {
        HardwareOptions[0].Label = T("hardwareAuto");
        if (_hardwareStateKey is not null)
        {
            DetectedHardware = T(_hardwareStateKey);
            return;
        }
        foreach (var option in HardwareOptions.Where(option => option.Mode != AiAccelerationMode.Auto))
        {
            var device = _hardware.FirstOrDefault(device => device.Kind == option.Mode && device.IsAvailable);
            option.IsAvailable = device is not null;
            option.Label = device is null ? LocalAiStatusFormatter.HardwareLabel(option.Mode, LocalizationViewModel.Current.Resolve) + " — " + T("unavailable") : LocalAiStatusFormatter.DeviceLine(device, LocalizationViewModel.Current.Resolve);
        }
        DetectedHardware = string.Join("\n", _hardware.Select(device => LocalAiStatusFormatter.DeviceLine(device, LocalizationViewModel.Current.Resolve)));
    }

    [RelayCommand]
    private async Task DetectHardwareAsync(CancellationToken cancellationToken)
    {
        if (models is null) { DetectedHardware = T(_hardwareStateKey = "hardwareDetectionUnavailable"); return; }
        DetectedHardware = T(_hardwareStateKey = "queryingOnnx");
        try { _hardware = await models.GetAvailableHardwareAsync(cancellationToken); }
        catch (OperationCanceledException) { return; }
        catch (Exception) { DetectedHardware = T(_hardwareStateKey = "onnxRuntimeFailed"); return; }
        RefreshDewDevices(SelectedDewDevice?.Key ?? "");
        _hardwareStateKey = null;
        RefreshHardwareLabels();
        SelectDetectedProfile();
        // GPU exports are marked only after the runtime reported which devices exist.
        RefreshInstalledRemoteModels();
        RefreshStatus();
    }

    // Compare editable fields only. Discovery, validation and progress are not edits.
    private object? _savedFields;
    private object EditableFields() => new
    {
        Enabled, AiCompletionEnabled, HardwareIndex, ModelDirectory, Reference = SelectedModelOption?.Reference,
        External = SelectedModelOption?.IsExternal, ChatEnabled, ChatModel, ContextTokensText, MaximumTokensText,
        ModelIdleTimeoutMinutes, AgentModelIdleTimeoutMinutes, DelayMilliseconds, UseDictionary,
        UseInputPanelContext, UseResultPanelContext, UseEditorContext, IncrementalTab, CompletionAutoOpenOnTrigger,
        CompletionEnterAccepts, Profile = SelectedAgentProfile?.Id, DewDevice = SelectedDewDevice?.Key, Profiles = SnapshotHardwareProfiles(),
        Hardware = _hardwareProfileLocked ? SelectedHardwareProfile?.Name : null
    };

    private Task<IReadOnlyList<LocalModelValidation>> DiscoverPackagesAsync(string directory, CancellationToken token) =>
        catalog is not null ? catalog.DiscoverAsync(directory, token) : models!.DiscoverModelsAsync(directory, token);

    private static IEnumerable<LocalModelOption> AgentPackages(IEnumerable<LocalModelValidation> found) =>
        found.Where(candidate => candidate.Validity == LocalModelValidity.Valid && candidate.Model is { } definition &&
                Application.Agents.LocalAgentProvider.CanServeAgent(definition))
            .Select(candidate => new LocalModelOption(FolderOf(candidate.Path), false, candidate));

    internal bool HasModelCatalog => catalog is not null || models is not null;
    internal AutocompleteSettings SavedSettings => _loaded;

    internal async Task<LocalModelOption[]> DiscoverAgentPackagesAsync(CancellationToken token)
    {
        var directory = string.IsNullOrWhiteSpace(_loaded.ModelDirectory) ? DefaultDirectory : _loaded.ModelDirectory.Trim();
        return AgentPackages(await DiscoverPackagesAsync(directory, token)).ToArray();
    }

    internal async Task SelectAgentPackageAsync(LocalModelOption package, bool automatic, CancellationToken token)
    {
        var saved = _loaded;
        var current = (await DiscoverAgentPackagesAsync(token)).FirstOrDefault(item =>
            string.Equals(item.Reference, package.Reference, PathComparison));
        if (current is null || saved != _loaded || HasPendingChanges) throw new InvalidOperationException();
        var profile = AgentModelProfiles.ForInstalledPackage(current.Reference, current.Model!.Metadata);
        var next = saved with { ChatModel = current.Reference, AgentProfile = automatic ? "" : profile?.Id ?? "" };
        await save(next);
        Load(next);
    }

    internal bool HasPendingChanges => _savedFields is not null && !_savedFields.Equals(EditableFields());
    internal void BeginEditing() => _savedFields = EditableFields();
    internal void DiscardEdits() => Load(_loaded);

    private async Task PersistAsync()
    {
        var settings = Snapshot();
        var fields = EditableFields();
        await save(settings);
        _loaded = settings;
        _savedFields = fields;
        OnPropertyChanged(nameof(HasPendingChanges));
    }

    [RelayCommand]
    private async Task ApplyAsync()
    {
        IsBusy = true;
        try { await PersistAsync(); OperationStatus = T("autocompleteSaved"); RefreshStatus(); }
        catch (ArgumentException ex) { OperationStatus = ex.Message; }
        catch (Exception) { OperationStatus = T("autocompleteNotSaved"); }
        finally { IsBusy = false; }
    }

    [RelayCommand]
    private async Task TestAsync(CancellationToken cancellationToken)
    {
        IsBusy = true;
        try
        {
            await PersistAsync();
            OperationStatus = T("testingModel");
            TestReport = "";
            var report = await service.RunModelTestAsync(cancellationToken);
            TestReport = LocalAiStatusFormatter.FormatReport(report, LocalizationViewModel.Current.Resolve);
            OperationStatus = report.Message;
            RefreshStatus();
        }
        catch (OperationCanceledException) { OperationStatus = T("testCancelled"); }
        catch (ArgumentException ex) { OperationStatus = ex.Message; }
        catch (LocalModelUnavailableException ex) { OperationStatus = ex.Message; }
        catch (Exception) { OperationStatus = T("testIncomplete"); }
        finally { IsBusy = false; }
    }

    private Task<LocalModelValidation>? Validate(string path) => catalog?.ValidateAsync(path) ?? models?.ValidateModelAsync(path);

    private LocalModelOption Add(LocalModelOption option)
    {
        Models.Add(option);
        return option;
    }

    private static string FolderOf(string path) => Path.GetFileName(Path.TrimEndingDirectorySeparator(path));

    private void UpdateModelDetails()
    {
        var option = SelectedModelOption;
        if (option?.Model is not { } model)
        {
            ModelDetails = option?.Validation is { Model: null } rejected ? rejected.Status.Message : "";
            RefreshAgentRole();
            return;
        }
        var metadata = model.Metadata;
        var parts = new List<string> { model.Architecture };
        if (metadata?.Parameters is { } parameters) parts.Add(parameters);
        if (metadata?.Version is { } version) parts.Add(F("modelVersion", version));
        parts.Add(F("modelCapabilities", CapabilityText(model.Capabilities)));
        if (metadata is { Domain.Count: > 0 }) parts.Add(F("modelDomain", string.Join(", ", metadata.Domain)));
        if (metadata?.Hardware is { } hardware) parts.Add(F("declaredHardware", string.Join(", ", hardware.Select(mode => LocalAiStatusFormatter.HardwareLabel(mode, LocalizationViewModel.Current.Resolve)))));
        parts.Add(model.Path);
        ModelDetails = string.Join(" · ", parts);
        RefreshAgentRole();
    }

    private static string CapabilityText(LocalModelCapabilities capabilities)
    {
        var names = new (LocalModelCapabilities Flag, string Name)[]
        {
            (LocalModelCapabilities.Autocomplete, "autocomplete"), (LocalModelCapabilities.Chat, "chat"),
            (LocalModelCapabilities.Fim, "FIM"), (LocalModelCapabilities.Embeddings, "embeddings")
        }.Where(entry => capabilities.HasFlag(entry.Flag)).Select(entry => entry.Name).ToArray();
        return names.Length == 0 ? T("none") : string.Join(", ", names);
    }
}
