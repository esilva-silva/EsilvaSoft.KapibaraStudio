using EsilvaSoft.KapibaraStudio.Application.Agents;
using System.ComponentModel;
using System.Text.Json;
using System.Globalization;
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
            RefreshToolResultFormats(settings.AgentToolResultFormat);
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
            AgentToolResultFormat = SelectedToolResultFormat?.Value ?? AgentToolResultFormat.Automatic,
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
        CompletionEnterAccepts, Profile = SelectedAgentProfile?.Id, DewDevice = SelectedDewDevice?.Key, ToolResultFormat = SelectedToolResultFormat?.Value, Profiles = SnapshotHardwareProfiles(),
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


    [ObservableProperty] private DewDeviceOption? _selectedDewDevice;
    [ObservableProperty] private IReadOnlyList<DewDeviceOption> _dewDevices = [];
    public bool ShowDewDevice => ChatEnabled && SelectedAgentProfile?.Id is "" or "nano";
    public string DewStatus => service.Status.DewRoute is { } route
        ? $"{route.Name} · {route.ContextTokens} tokens" + (route.Reason is null ? "" : " · " + T(route.Reason)) : "";

    [ObservableProperty] private ToolResultFormatOption? _selectedToolResultFormat;
    [ObservableProperty] private IReadOnlyList<ToolResultFormatOption> _toolResultFormats = [];

    private void RefreshToolResultFormats(AgentToolResultFormat value)
    {
        ToolResultFormatOption[] options =
        [
            new(AgentToolResultFormat.Automatic, T("agentToolResultFormatAutomatic")),
            new(AgentToolResultFormat.Json, T("agentToolResultFormatJson")),
            new(AgentToolResultFormat.Toon, T("agentToolResultFormatToon")),
        ];
        ToolResultFormats = options;
        SelectedToolResultFormat = options.First(option => option.Value == value);
    }

    private void RefreshDewDevices(string key)
    {
        var options = new List<DewDeviceOption> { new("", T("agentProfileAutomatic")) };
        options.AddRange(_hardware.Where(h => h.IsAvailable && h.DeviceKey is not null)
            .Select(h => new DewDeviceOption(h.DeviceKey!, h.Name)));
        options.Add(new("cpu", "CPU"));
        if (!options.Any(option => option.Key == key)) options.Add(new(key, key + " · " + T("dewMissing")));
        DewDevices = options;
        SelectedDewDevice = options.First(option => option.Key == key);
    }

    private const double GiB = 1024d * 1024 * 1024;

    /// <summary>Automatic first, then the DirectML profiles from the smallest; unpublished ones stay listed and say so.</summary>
    public ObservableCollection<AgentProfileOption> AgentProfiles { get; } = AgentProfileCatalog.CreateAgentProfiles();

    /// <summary>Saved profile id; empty is automatic (the largest installed profile that fits the GPU budget).</summary>
    [ObservableProperty] private AgentProfileOption? _selectedAgentProfile;

    /// <summary>Idle minutes before the resident agent model is unloaded; separate from the autocomplete timeout.</summary>
    [ObservableProperty] private decimal _agentModelIdleTimeoutMinutes = 5;

    public string AgentProfileDetail => SelectedAgentProfile?.Detail ?? "";

    /// <summary>A fixed profile skips the memory check: the turn may still reduce context or fall to a smaller profile.</summary>
    public string AgentProfileWarning => ChatEnabled && SelectedAgentProfile?.Profile is { } profile
        ? profile.Id == "nano" ? T("dewPolicy") : profile.IsPublished
            ? F("agentProfileOverrideWarning", profile.DisplayName)
            : F("agentProfileNotPublishedWarning", profile.DisplayName)
        : "";

    public bool HasAgentProfileWarning => AgentProfileWarning.Length > 0;

    partial void OnSelectedAgentProfileChanged(AgentProfileOption? value)
    {
        OnPropertyChanged(nameof(ShowDewDevice));
        OnPropertyChanged(nameof(AgentProfileDetail));
        OnPropertyChanged(nameof(AgentProfileWarning));
        OnPropertyChanged(nameof(HasAgentProfileWarning));
    }

    private void LoadAgentProfile(AutocompleteSettings settings)
    {
        SelectedAgentProfile = AgentProfiles.FirstOrDefault(option => option.Id == settings.AgentProfile) ?? AgentProfiles[0];
        AgentModelIdleTimeoutMinutes = settings.AgentModelIdleTimeoutMinutes;
    }

    private void RefreshAgentProfileLanguage()
    {
        RefreshDewDevices(SelectedDewDevice?.Key ?? "");
        RefreshToolResultFormats(SelectedToolResultFormat?.Value ?? AgentToolResultFormat.Automatic);
        foreach (var option in AgentProfiles) AgentProfileCatalog.Localize(option);
        OnSelectedAgentProfileChanged(SelectedAgentProfile);
    }



    private const int ProductContextMaximum = AutocompleteSettings.AbsoluteContextMaximum;
    private const int ProductCompletionMaximum = AutocompleteSettings.AbsoluteCompletionMaximum;
    private const int UnknownModelContextMaximum = 8192;
    private const int UnknownModelCompletionMaximum = 256;
    private readonly ObservableCollection<AiHardwareProfileSettings> _hardwareProfiles = [];
    private ReadOnlyObservableCollection<AiHardwareProfileSettings>? _hardwareProfilesView;
    private bool _hardwareProfileLocked;
    private bool _selectingDetectedProfile;
    private bool _tokenBudgetIsConservative;

    public ObservableCollection<string> ContextTokenSuggestions { get; } = [];
    public ObservableCollection<string> MaximumTokenSuggestions { get; } = [];
    public ReadOnlyObservableCollection<AiHardwareProfileSettings> HardwareProfiles => _hardwareProfilesView ??= new(_hardwareProfiles);
    public bool HasSelectedHardwareProfile => SelectedHardwareProfile is not null;
    public bool HasTokenBudgetWarning => TokenBudgetWarning.Length > 0;
    public bool HasTokenBudgetError => TokenBudgetWarning.Length > 0 && !_tokenBudgetIsConservative;
    public string HardwareProfileSummary => SelectedHardwareProfile is { } profile
        ? F("hardwareProfileSummary", profile.Vendor, profile.Name, profile.MemoryBytes / 1024d / 1024d / 1024d, AiHardwareTiers.Label(AiHardwareTiers.For(profile.MemoryBytes)))
        : T("hardwareDetectionWaiting");

    [ObservableProperty] private string _contextTokensText = "2048";
    [ObservableProperty] private string _maximumTokensText = "32";
    [ObservableProperty, NotifyPropertyChangedFor(nameof(HasTokenBudgetWarning), nameof(HasTokenBudgetError))] private string _tokenBudgetWarning = "";
    [ObservableProperty, NotifyPropertyChangedFor(nameof(HasSelectedHardwareProfile), nameof(HardwareProfileSummary))]
    private AiHardwareProfileSettings? _selectedHardwareProfile;
    [ObservableProperty] private string _hardwareProfileVendor = "";
    [ObservableProperty] private string _hardwareProfileName = "";
    [ObservableProperty] private string _hardwareProfileMemoryGiB = "";

    private bool _replacingTokenSuggestions;

    partial void OnContextTokensTextChanged(string value)
    {
        if (_replacingTokenSuggestions) return;
        if (AutocompleteTokenBudget.TryParse(value, out var parsed)) ContextTokens = parsed;
        RefreshTokenBudget();
    }

    partial void OnMaximumTokensTextChanged(string value)
    {
        if (_replacingTokenSuggestions) return;
        if (AutocompleteTokenBudget.TryParse(value, out var parsed)) MaximumTokens = parsed;
        RefreshTokenBudget();
    }

    partial void OnContextTokensChanged(int value)
    {
        if (ContextTokensText != AutocompleteTokenBudget.Format(value)) ContextTokensText = AutocompleteTokenBudget.Format(value);
        RefreshTokenBudget();
    }

    partial void OnMaximumTokensChanged(int value)
    {
        if (MaximumTokensText != AutocompleteTokenBudget.Format(value)) MaximumTokensText = AutocompleteTokenBudget.Format(value);
        RefreshTokenBudget();
    }

    partial void OnSelectedHardwareProfileChanged(AiHardwareProfileSettings? value)
    {
        if (!_loading && value is not null && !_selectingDetectedProfile) _hardwareProfileLocked = true;
        ApplyRecommendedBudget();
        RefreshTokenBudget();
    }

    /// <summary>Commits the editable ComboBox text before save/test, including values entered without selecting a suggestion.</summary>
    public void CommitTokenEditors()
    {
        if (AutocompleteTokenBudget.TryParse(ContextTokensText, out var context)) ContextTokens = context;
        if (AutocompleteTokenBudget.TryParse(MaximumTokensText, out var completion)) MaximumTokens = completion;
        RefreshTokenBudget();
    }

    [RelayCommand]
    private void AddHardwareProfile()
    {
        if (string.IsNullOrWhiteSpace(HardwareProfileName) || !double.TryParse(HardwareProfileMemoryGiB, out var gib) || gib <= 0 || gib > 1024)
        {
            OperationStatus = T("hardwareProfileRequired");
            return;
        }
        var profile = new AiHardwareProfileSettings(
            string.IsNullOrWhiteSpace(HardwareProfileVendor) ? "GPU" : HardwareProfileVendor.Trim(),
            HardwareProfileName.Trim(),
            (long)(gib * 1024 * 1024 * 1024));
        _hardwareProfiles.Remove(_hardwareProfiles.FirstOrDefault(item => string.Equals(item.Name, profile.Name, StringComparison.OrdinalIgnoreCase))!);
        _hardwareProfiles.Add(profile);
        SelectedHardwareProfile = profile;
        HardwareProfileVendor = HardwareProfileName = HardwareProfileMemoryGiB = "";
        OperationStatus = F("hardwareProfileAdded", profile.Vendor, profile.Name);
    }

    [RelayCommand]
    private void RemoveHardwareProfile()
    {
        if (SelectedHardwareProfile is not { } profile) return;
        _hardwareProfiles.Remove(profile);
        _hardwareProfileLocked = false;
        SelectedHardwareProfile = null;
        OperationStatus = T("hardwareProfileRemoved");
    }

    private void LoadBudgetSettings(AutocompleteSettings settings)
    {
        _hardwareProfiles.Clear();
        foreach (var preset in AiHardwareTiers.Presets) _hardwareProfiles.Add(preset);
        try
        {
            var profiles = string.IsNullOrWhiteSpace(settings.HardwareProfilesJson)
                ? []
                : JsonSerializer.Deserialize<AiHardwareProfileSettings[]>(settings.HardwareProfilesJson) ?? [];
            foreach (var profile in profiles.Where(HardwareProfileCatalog.IsValid).Where(profile => !_hardwareProfiles.Any(existing => string.Equals(existing.Name, profile.Name, StringComparison.OrdinalIgnoreCase))))
                _hardwareProfiles.Add(profile);
        }
        catch (JsonException) { }
        SelectedHardwareProfile = _hardwareProfiles.FirstOrDefault(profile => string.Equals(profile.Name, settings.SelectedHardwareProfile, StringComparison.OrdinalIgnoreCase));
        _hardwareProfileLocked = !string.IsNullOrWhiteSpace(settings.SelectedHardwareProfile);
        ContextTokensText = settings.ContextTokens.ToString(CultureInfo.InvariantCulture);
        MaximumTokensText = settings.MaximumCompletionTokens.ToString(CultureInfo.InvariantCulture);
        RefreshTokenBudget();
    }

    private void SelectDetectedProfile()
    {
        if (_hardwareProfileLocked) return;
        var memory = DetectMemoryBytes();
        var tier = AiHardwareTiers.For(memory);
        _selectingDetectedProfile = true;
        try
        {
            SelectedHardwareProfile = _hardwareProfiles.FirstOrDefault(profile => AiHardwareTiers.For(profile.MemoryBytes) == tier)
                ?? AiHardwareTiers.Presets[0];
        }
        finally { _selectingDetectedProfile = false; }
    }

    private void ApplyRecommendedBudget()
    {
        if (_loading || _selectingDetectedProfile || SelectedHardwareProfile is not { } profile) return;
        var recommendation = AiHardwareTiers.Recommendation(AiHardwareTiers.For(profile.MemoryBytes));
        var model = SelectedModelOption?.Model;
        var maximumCompletion = Math.Min(ProductCompletionMaximum, model?.AutocompleteMaximumTokens ?? UnknownModelCompletionMaximum);
        var completion = Math.Min(recommendation.CompletionTokens, maximumCompletion);
        var maximumContext = Math.Min(ProductContextMaximum, model?.ContextLength ?? UnknownModelContextMaximum);
        maximumContext = Math.Max(64, maximumContext - completion - AutocompleteTokenBudget.PromptOverheadTokens);
        var context = Math.Min(recommendation.ContextTokens, maximumContext);
        // The package's recommendation is the model tier's validated budget (Nano 4k/64, Small 8k/128, Big 16k/128 for
        // the cursor-in-call students) and wins over the hardware tier, which only guesses for packages that declare
        // none. The model window still bounds both.
        if (model?.Metadata?.RecommendedCompletionTokens is { } recommendedCompletion)
            completion = Math.Min(recommendedCompletion, maximumCompletion);
        if (model?.Metadata?.RecommendedContextTokens is { } recommendedContext)
        {
            var window = Math.Min(ProductContextMaximum, model.ContextLength ?? UnknownModelContextMaximum);
            context = Math.Min(recommendedContext, Math.Max(64, window - completion - AutocompleteTokenBudget.PromptOverheadTokens));
            maximumContext = Math.Max(maximumContext, context + completion);
        }
        completion = Math.Min(completion, Math.Max(1, maximumContext - context));
        SetEffectiveWhileLoading(() =>
        {
            ContextTokens = Math.Max(64, context);
            MaximumTokens = Math.Max(1, completion);
        });
    }

    private void RefreshTokenBudget()
    {
        var suggestions = BuildSuggestions();
        // The editable ComboBoxes clear their text when the suggestion they matched leaves the list; the cleared text flows
        // back through the binding and used to leave both fields blank, which blocked Save. Keep the values across the swap.
        var contextText = ContextTokensText;
        var maximumText = MaximumTokensText;
        _replacingTokenSuggestions = true;
        try
        {
            Replace(ContextTokenSuggestions, suggestions.Context);
            Replace(MaximumTokenSuggestions, suggestions.Completion);
        }
        finally { _replacingTokenSuggestions = false; }
        if (!string.Equals(ContextTokensText, contextText, StringComparison.Ordinal)) ContextTokensText = contextText;
        if (!string.Equals(MaximumTokensText, maximumText, StringComparison.Ordinal)) MaximumTokensText = maximumText;
        var contextIsValid = AutocompleteTokenBudget.TryParse(ContextTokensText, out var parsedContext);
        var completionIsValid = AutocompleteTokenBudget.TryParse(MaximumTokensText, out var parsedCompletion);
        var context = contextIsValid ? parsedContext : 0;
        var completion = completionIsValid ? parsedCompletion : 0;
        var modelLimit = SelectedModelOption?.Model?.ContextLength;
        var effectiveContext = modelLimit ?? UnknownModelContextMaximum;
        var maximumContext = Math.Min(ProductContextMaximum, effectiveContext);
        var maximumCompletion = Math.Min(ProductCompletionMaximum, SelectedModelOption?.Model?.AutocompleteMaximumTokens ?? UnknownModelCompletionMaximum);
        _tokenBudgetIsConservative = false;
        TokenBudgetWarning = !contextIsValid
            ? T("contextTokensDigitsOnly")
            : !completionIsValid
                ? T("completionTokensDigitsOnly")
                : context < 64 || context > maximumContext
                    ? F("contextTokensRange", AutocompleteTokenBudget.Format(maximumContext))
                    : completion < 1 || completion > maximumCompletion
                        ? F("completionTokensRange", AutocompleteTokenBudget.Format(maximumCompletion))
                            : (long)context + completion + AutocompleteTokenBudget.PromptOverheadTokens > effectiveContext
                            ? F("tokenWindowExceeded", AutocompleteTokenBudget.Format(effectiveContext))
                            : SelectedModelOption?.Model?.ContextLength is null
                                ? SetConservativeWarning()
                                : "";
    }

    private string SetConservativeWarning()
    {
        _tokenBudgetIsConservative = true;
        return F("conservativeTokenWindow", UnknownModelContextMaximum);
    }

    private (IReadOnlyList<string> Context, IReadOnlyList<string> Completion) BuildSuggestions()
    {
        var model = SelectedModelOption?.Model;
        var memory = SelectedHardwareProfile?.MemoryBytes ?? DetectMemoryBytes();
        var usable = Math.Max(0, memory * 0.70 - (model?.ModelSizeBytes ?? 0));
        var tier = AiHardwareTiers.For(memory);
        var memoryContext = tier switch
        {
            AiHardwareTier.NoAccelerator => 512,
            AiHardwareTier.Basic => 1024,
            AiHardwareTier.Intermediate => 2048,
            AiHardwareTier.Advanced => 4096,
            _ => 8192
        };
        if (usable < 512L * 1024 * 1024) memoryContext = Math.Min(memoryContext, 512);
        var effectiveContext = Math.Min(ProductContextMaximum, model?.ContextLength ?? UnknownModelContextMaximum);
        var selectedCompletion = AutocompleteTokenBudget.TryParse(MaximumTokensText, out var parsedCompletion)
            ? parsedCompletion
            : Math.Min(AiHardwareTiers.Recommendation(tier).CompletionTokens, Math.Min(ProductCompletionMaximum, model?.AutocompleteMaximumTokens ?? UnknownModelCompletionMaximum));
        var recommendedContext = model?.Metadata?.RecommendedContextTokens;
        // The package's recommendation lifts the memory guess (it is the model tier's validated window); the model
        // window still bounds every suggestion.
        var maxContext = Math.Min(effectiveContext - selectedCompletion - AutocompleteTokenBudget.PromptOverheadTokens,
            Math.Max(memoryContext, recommendedContext ?? 0));
        maxContext = Math.Max(0, maxContext);
        var context = new HashSet<int>(new[] { 64, 128, 256, 512, 1024, 2048, 4096, 8192, 16384, recommendedContext ?? 0 }.Where(value => value >= 64 && value <= maxContext));
        var currentContext = AutocompleteTokenBudget.TryParse(ContextTokensText, out var parsedContext) ? parsedContext : 0;
        var maxCompletion = Math.Min(ProductCompletionMaximum, model?.AutocompleteMaximumTokens ?? UnknownModelCompletionMaximum);
        maxCompletion = Math.Min(maxCompletion, Math.Max(0, effectiveContext - currentContext - AutocompleteTokenBudget.PromptOverheadTokens));
        var recommendedCompletion = model?.Metadata?.RecommendedCompletionTokens;
        var completion = new HashSet<int>(new[] { 1, 8, 16, 32, 64, 128, 256, 512, 1024, 2048, 4096, 8192, recommendedCompletion ?? 0 }.Where(value => value >= 1 && value <= maxCompletion));
        return (context.OrderBy(value => value).Select(AutocompleteTokenBudget.Format).ToArray(), completion.OrderBy(value => value).Select(AutocompleteTokenBudget.Format).ToArray());
    }

    private long DetectMemoryBytes()
    {
        var selectedMode = Enum.IsDefined((AiAccelerationMode)HardwareIndex) ? (AiAccelerationMode)HardwareIndex : AiAccelerationMode.Auto;
        if (selectedMode == AiAccelerationMode.Cpu)
            return GC.GetGCMemoryInfo().TotalAvailableMemoryBytes;
        var gpu = _hardware.FirstOrDefault(device => device.Kind == AiAccelerationMode.Gpu && device.IsAvailable && device.MemoryBytes is > 0);
        return gpu?.MemoryBytes ?? GC.GetGCMemoryInfo().TotalAvailableMemoryBytes;
    }

    private static void Replace(ObservableCollection<string> target, IEnumerable<string> values)
    {
        var next = values.ToArray();
        if (target.SequenceEqual(next, StringComparer.Ordinal)) return;
        target.Clear();
        foreach (var value in next) target.Add(value);
    }

    private void UpdateBudgetModelDetails()
    {
        RefreshTokenBudget();
    }

    private string SnapshotHardwareProfiles()
    {
        return HardwareProfileCatalog.SerializeCustom(_hardwareProfiles);
    }



    /// <summary>
    /// The agent may follow the autocomplete model only when that package also serves the agent role, by the same
    /// rule the provider applies (<see cref="LocalAgentProvider.CanServeAgent"/>). An unvalidated choice cannot be followed.
    /// </summary>
    public bool CanAgentFollowAutocomplete => SelectedModelOption?.Model is { } model && LocalAgentProvider.CanServeAgent(model);

    /// <summary>
    /// Explains a saved "follow the autocomplete model" choice whose package cannot serve the agent. The choice is kept
    /// as saved: the preferences never pick another model for the agent on their own.
    /// </summary>
    public string AgentModelWarning =>
        ChatEnabled && _chatModel.Length == 0 && SelectedModelOption?.Model is { } model && !LocalAgentProvider.CanServeAgent(model)
            ? F("autocompleteModelCannotServeAgent", model.Name) : "";

    public bool HasAgentModelWarning => AgentModelWarning.Length > 0;

    protected override void OnPropertyChanged(PropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (e.PropertyName is nameof(ChatModel) or nameof(ChatEnabled) or nameof(SelectedModelOption)) RefreshAgentRole();
        if (e.PropertyName is nameof(ChatEnabled)) OnSelectedAgentProfileChanged(SelectedAgentProfile);
    }

    /// <summary>Re-evaluates the follow option; also called when the selected package finishes validating in place.</summary>
    private void RefreshAgentRole()
    {
        OnPropertyChanged(nameof(CanAgentFollowAutocomplete));
        OnPropertyChanged(nameof(AgentModelWarning));
        OnPropertyChanged(nameof(HasAgentModelWarning));
        UseAutocompleteModelForAgentCommand.NotifyCanExecuteChanged();
    }



    public ObservableCollection<RemoteModelOption> RemoteModels { get; } = [];
    private readonly RemoteModelCatalogProjection _remoteCatalog = new();
    [ObservableProperty] private bool _showLegacyModels;

    partial void OnShowLegacyModelsChanged(bool value) => RefreshInstalledRemoteModels();

    public bool HasRemoteSource => _remote is not null;
    public bool HasSelectedRemoteModel => SelectedRemoteModel is not null;
    public bool HasRemoteModelDetails => RemoteModelDetails.Length > 0;
    public bool HasDownloadStatus => DownloadStatus.Length > 0;
    public string DownloadPercent => $"{DownloadProgress:F0}%";

    /// <summary>Card of the source model, falling back to the folder of the export.</summary>
    public Uri? SelectedRemoteModelCardUrl => SelectedRemoteModel?.Variant.BaseModelUrl ?? SelectedRemoteModel?.Variant.PageUrl;

    public string RemoteSourceNotice => _remote is null ? ""
        : F("remoteSourceNotice", string.Join(", ", _remote.RepositoryUrls.Select(url => url.AbsolutePath.Trim('/'))));

    public string RemoteModelDetails => SelectedRemoteModel is not { } option ? ""
        : !option.Variant.IsInstallable ? F("remoteModelLicense", option.Variant.License ?? T("licenseNotProvided"))
        : F("remoteModelDetails", option.Variant.License ?? T("licenseNotProvided"), option.IsInstalled ? T("alreadyInstalledAt") : T("installsAt"))
          + Path.Combine(EffectiveModelDirectory, option.Variant.FolderName)
          + (option.VersionDetail.Length == 0 ? "" : Environment.NewLine + option.VersionDetail);

    [ObservableProperty, NotifyPropertyChangedFor(nameof(RemoteModelDetails), nameof(HasRemoteModelDetails), nameof(HasSelectedRemoteModel), nameof(SelectedRemoteModelCardUrl))]
    [NotifyCanExecuteChangedFor(nameof(DownloadModelCommand))]
    private RemoteModelOption? _selectedRemoteModel;
    [ObservableProperty] private string _remoteModelsPlaceholder = T("remoteModelsNotLoaded");
    [ObservableProperty, NotifyCanExecuteChangedFor(nameof(DownloadModelCommand))] private bool _isDownloadingModel;
    [ObservableProperty, NotifyPropertyChangedFor(nameof(DownloadPercent))] private double _downloadProgress;
    [ObservableProperty, NotifyPropertyChangedFor(nameof(HasDownloadStatus))] private string _downloadStatus = "";

    partial void OnModelDirectoryChanged(string value) => RefreshInstalledRemoteModels();

    /// <summary>Fetches the published list the first time the window opens; later openings only recheck what is installed.</summary>
    public Task LoadRemoteModelsIfNeededAsync()
    {
        if (_remote is null || IsDownloadingModel) return Task.CompletedTask;
        if (RemoteModels.Count == 0) return LoadRemoteModelsCommand.ExecuteAsync(null);
        RefreshInstalledRemoteModels();
        return Task.CompletedTask;
    }

    /// <summary>Creates the effective models directory when missing, so the file manager can open it.</summary>
    public string? EnsureModelsDirectory()
    {
        var directory = EffectiveModelDirectory;
        if (directory.Length == 0)
        {
            OperationStatus = T("modelsDirectoryUndefined");
            return null;
        }
        try { return directories?.EnsureExists(directory) ?? throw new NotSupportedException("Model directory service is unavailable."); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            OperationStatus = F("createDirectoryFailed", directory, ex.Message);
            return null;
        }
    }

    /// <summary>Captures the effective directory, creates it through the directory port, then opens that exact target.</summary>
    public async Task OpenModelsDirectoryAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (directoryLauncher is null)
        {
            OperationStatus = F("createDirectoryFailed", EffectiveModelDirectory, T("openFailed"));
            return;
        }
        if (EnsureModelsDirectory() is not { } directory) return;
        try
        {
            if (!await directoryLauncher.OpenAsync(directory, cancellationToken))
                OperationStatus = F("createDirectoryFailed", directory, "");
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
        catch (Exception ex) { OperationStatus = F("createDirectoryFailed", directory, ex.Message); }
    }

    internal static string FormatSize(long bytes) => bytes >= 1_000_000_000
        ? string.Create(CultureInfo.CurrentCulture, $"{bytes / 1_000_000_000d:0.##} GB")
        : string.Create(CultureInfo.CurrentCulture, $"{Math.Max(1, Math.Round(bytes / 1_000_000d)):0} MB");

    [RelayCommand]
    private async Task LoadRemoteModelsAsync(CancellationToken cancellationToken)
    {
        if (_remote is null) return;
        RemoteModelsPlaceholder = T("remoteModelsLoading");
        try
        {
            var variants = await _remote.ListAsync(cancellationToken);
            ShowRemoteModels(variants, SelectedRemoteModel?.Variant);
            RemoteModelsPlaceholder = variants.Count == 0 ? T("remoteModelsNone") : T("remoteModelsChoose");
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { RemoteModelsPlaceholder = T("remoteModelsNotLoaded"); }
        catch (Exception) { RemoteModelsPlaceholder = T("remoteModelsUnavailable"); }
    }

    private bool CanDownloadModel() => _remote is not null && SelectedRemoteModel is { IsInstalled: false, Variant.IsInstallable: true } && !IsDownloadingModel;

    [RelayCommand(CanExecute = nameof(CanDownloadModel), IncludeCancelCommand = true)]
    private async Task DownloadModelAsync(CancellationToken cancellationToken)
    {
        if (_remote is not { } remote || SelectedRemoteModel is not { IsInstalled: false, Variant.IsInstallable: true } option || IsDownloadingModel) return;
        var variant = option.Variant;
        var directory = EffectiveModelDirectory;
        IsDownloadingModel = true;
        DownloadProgress = 0;
        DownloadStatus = F("downloadModelTo", variant.Title, directory);
        using var operation = _operations?.Begin(F("downloadModelTo", variant.Title, directory), ApplicationOperationPriority.Normal, canCancel: true, cancellationToken);
        var token = operation?.Token ?? cancellationToken;
        var progress = new Progress<RemoteModelProgress>(update =>
        {
            if (!IsDownloadingModel) return;
            DownloadProgress = update.TotalBytes > 0 ? Math.Clamp(100d * update.CompletedBytes / update.TotalBytes, 0, 100) : 0;
            DownloadStatus = F("downloadModelProgress", variant.Title, FormatSize(update.CompletedBytes), FormatSize(update.TotalBytes));
            operation?.Report(update.CompletedBytes, update.TotalBytes);
        });
        try
        {
            // Hashing gigabytes stays off the UI thread; Progress<T> marshals updates back.
            var path = await Task.Run(() => remote.DownloadAsync(variant, directory, progress, token), CancellationToken.None);
            operation?.Complete(ApplicationOperationStatus.Success, F("modelDownloadedOperation", variant.Title));
            IsDownloadingModel = false;
            DownloadProgress = 100;
            await RefreshModelsCommand.ExecuteAsync(null);
            if (variant.RequiresUnsupportedRuntime)
            {
                DownloadStatus = F("modelDownloadedRuntimePending", variant.Title, path);
            }
            else if (SnapdragonModelPublications.Matches(variant))
            {
                DownloadStatus = F("modelDownloadedSnapdragonReady", variant.Title, path);
            }
            else if (Models.FirstOrDefault(model => !model.IsExternal && string.Equals(model.Reference, variant.FolderName, PathComparison)) is { } installed)
            {
                SelectedModelOption = installed;
                DownloadStatus = F("modelInstalledSave", variant.Title, path);
            }
            // A package that serves only the agent never enters the autocomplete list: it becomes the agent model instead.
            else if (AgentModels.FirstOrDefault(model => model.Model is not null && string.Equals(model.Reference, variant.FolderName, PathComparison)) is { } agent)
            {
                ChatModel = agent.Reference;
                DownloadStatus = F("agentModelInstalledSave", variant.Title, path);
            }
            else DownloadStatus = F("modelCatalogMissed", path);
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            operation?.Complete(ApplicationOperationStatus.Cancelled, T("modelDownloadCancelled"));
            DownloadStatus = T("downloadCancelledResume");
        }
        catch (Exception ex)
        {
            operation?.Complete(ApplicationOperationStatus.Error, F("modelNotDownloaded", ex.Message));
            DownloadStatus = F("downloadIncomplete", ex.Message);
        }
        finally
        {
            IsDownloadingModel = false;
            RefreshInstalledRemoteModels();
        }
    }

    private void RefreshInstalledRemoteModels()
    {
        if (_remoteCatalog.AvailableVariants.Count > 0) ShowRemoteModels(_remoteCatalog.AvailableVariants, SelectedRemoteModel?.Variant);
    }

    private void ShowRemoteModels(IEnumerable<RemoteModelVariant> variants, RemoteModelVariant? selected)
    {
        var directory = EffectiveModelDirectory;
        // Only a completed detection that found no usable GPU marks GPU exports; an unknown state never warns.
        var gpuMissing = _hardware.Count > 0 && !_hardware.Any(device => device.Kind == AiAccelerationMode.Gpu && device.IsAvailable);
        var options = _remoteCatalog.Project(variants, directory, gpuMissing, () => ShowLegacyModels, Models, AgentModels, PathComparison, IsInstalled);
        RemoteModels.Clear();
        foreach (var option in options) RemoteModels.Add(option);
        SelectedRemoteModel = options.FirstOrDefault(option => selected is not null && option.Variant.FolderName == selected.FolderName)
            ?? options.FirstOrDefault(option => option.Variant.IsInstallable && !option.IsInstalled && !option.HardwareMissing && option.Identity?.Legacy != true)
            ?? options.FirstOrDefault(option => option.Variant.IsInstallable) ?? options.FirstOrDefault();
    }

    private bool IsInstalled(string directory, RemoteModelVariant variant)
    {
        if (directory.Length == 0 || !variant.IsInstallable) return false;
        try { return directories?.Exists(Path.Combine(directory, variant.FolderName)) == true; }
        catch (ArgumentException) { return false; }
    }

}
