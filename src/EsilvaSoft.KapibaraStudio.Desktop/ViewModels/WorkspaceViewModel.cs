using EsilvaSoft.KapibaraStudio.LocalAi.Core;
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Application.SchemaLearning;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Completion;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Desktop.Agents;

namespace EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

public sealed partial class WorkspaceViewModel : ObservableObject, IDisposable, IAgentChatHost
{
    private readonly WorkspaceAgentPanel _agentPanel;
    private readonly WorkspaceAgentEditors _agentEditors;
    private readonly AgentChatServicesFactory? _agentChatServices;
    private readonly IDisposable? _agentWorkspaceContextAttachment;
    private readonly IDisposable? _agentProposalTextAttachment;
    private string? _copilotCliExecutablePath;
    private readonly SemaphoreSlim _copilotCliSaveGate = new(1, 1);
    private readonly WorkspaceFileOperations _files;
    private readonly WorkspaceTabOperations _tabOperations;
    private readonly WorkspaceExplorerConnections _explorer;
    private readonly WorkspaceExplorerIndexDrop _indexDrop;
    private readonly WorkspaceService _workspace;
    private readonly WorkspaceStartupOperations _startup;
    private readonly IWorkspaceSessionRepository _sessions;
    private readonly TimeProvider _timeProvider;
    private readonly SemaphoreSlim _saveGate = new(1, 1);
    private CancellationTokenSource? _debounce;
    // Null suspends writes. Each successful load authorizes only the saves requested in that session.
    private volatile object? _sessionIdentity;
    private bool _disposed;
    private bool _updatingRecovery;
    private AutocompleteSettings _autocompleteSettings = new();
    // Persisted form kept as loaded (null = absent) so autosave never drops or materializes custom shortcuts.
    private EditorKeyBindings? _keyBindings;
    private readonly HashSet<Guid> _excludedProfiles = [];
    /// <summary>
    /// L15 opt-out (per-connection): null when no host wires one, in which case applying preferences and
    /// <see cref="SetLearnedSchemaExcludedAsync"/> are no-ops and the general flag alone still governs serving,
    /// exactly the null-conditional convention already used for the other optional collaborators below.
    /// </summary>
    private readonly ILearnedSchemaOptOut? _learnedSchemaOptOut;
    private readonly WorkspaceUuidOverrides _uuidOverrides = new();
    private readonly WorkspaceLayoutState _layout = new();
    private readonly SynchronizationContext? _context = SynchronizationContext.Current;
    private readonly bool _ownsMetadata;
    private readonly LocalizationViewModel _localization = LocalizationViewModel.Current;
    public WorkspaceService Workspace => _workspace;
    internal IWorkspaceFileService? WorkspaceFileService { get; }
    /// <summary>Autocomplete metadata; explorer loads write into it and connected roots allow refreshes.</summary>
    public IMetadataCache Metadata { get; }
    public ApplicationStatusViewModel Operations { get; }
    /// <summary>Last count read at startup, null while unknown or unavailable.</summary>
    public int? PendingCredentialRecoveryCount { get; private set; }
    public Task CredentialRecoveryCheck { get; private set; } = Task.CompletedTask;
    /// <summary>Startup preparation, detached from windows/editor requests and cancelled with the workspace.</summary>
    public Task ModelProvisioning { get; private set; } = Task.CompletedTask;
    public SnapdragonProvisioningReport? ModelProvisioningReport { get; private set; }
    public AppUpdateViewModel Updates { get; }
    public UuidPreferenceViewModel UuidPreferences { get; }
    public IdentifierPreferenceViewModel IdentifierPreferences { get; }
    [ObservableProperty] private UuidRepresentation _uuidRepresentation = UuidRepresentation.Standard;
    [ObservableProperty] private IdentifierRepresentationMode _identifierMode = IdentifierRepresentationMode.Standard;
    public IAutocompleteService AutocompleteService { get; }
    /// <summary>Deterministic catalog completion shared by all editor tabs.</summary>
    public ICompletionProvider? TraditionalCompletion { get; }
    /// <summary>Gerador determinístico da sugestão automática; independe de modelo de IA e de conexão aberta.</summary>
    public ICompletionProvider? InlinePreemptiveCompletion { get; }
    /// <summary>
    /// Provider da IA explícita (<c>Ctrl+;</c>), compartilhado por todas as abas — uma instância, um pipeline, um
    /// serviço de modelo. Nulo quando a composição não o registrou: o atalho então só abre a lista com o motivo.
    /// </summary>
    public IAiCompletionProvider? AiCompletion { get; }
    /// <summary>
    /// Sinal de uso da sessão, compartilhado por todas as abas: quem aprende é o usuário, não a aba, e uma sugestão
    /// aceita em uma aba deve subir na seguinte. É só memória — nomes, sem valores — e nunca chega ao LiteDB nem à
    /// sessão persistida. Compartilhar isto não é compartilhar cancelamento: o CancellationTokenSource segue por aba.
    /// </summary>
    public CompletionUsageTracker CompletionUsage { get; } = new();
    public AutocompleteSettingsViewModel AutocompletePreferences { get; }
    /// <summary>Effective editor shortcuts per command id; defaults until a readable session is loaded.</summary>
    public IReadOnlyDictionary<string, IReadOnlyList<EditorKeyGesture>> KeyBindings { get; private set; } = EditorKeyBindings.Resolve(null);
    /// <summary>
    /// Single dispatcher instance built from <see cref="KeyBindings"/>, shared by every tab. Immutable and stateless,
    /// so the desktop reuses this one instance across every key event instead of constructing a dispatcher per keystroke.
    /// </summary>
    public EditorCommandDispatcher Commands { get; private set; } = new(EditorKeyBindings.Resolve(null));
    public ExplorerDetailsViewModel Details { get; }
    public LocalizationViewModel Localization => _localization;
    public IReadOnlyList<WorkspaceThemeOption> ThemeOptions { get; } =
        [new("Sistema", "themeSystem"), new("Claro", "themeLight"), new("Escuro", "themeDark")];
    public IReadOnlyList<ApplicationLanguage> Languages { get; } = ApplicationLanguages.All;
    [ObservableProperty] private string _theme = "Sistema";
    [ObservableProperty] private string _language = ApplicationLanguages.DefaultCode;
    [ObservableProperty] private double _codeFontSize = 14;
    [ObservableProperty] private double _explorerWidth = 260;
    [ObservableProperty] private double _editorRatio = .6;
    [ObservableProperty] private bool _recoverDrafts = true;
    [ObservableProperty] private bool _recoverActiveProfile = true;
    private bool _schemaLearningEnabled;
    public bool CanChangeSchemaLearning => _sessionIdentity is not null;
    public bool SchemaLearningEnabled
    {
        get => _schemaLearningEnabled;
        set
        {
            if (!CanChangeSchemaLearning || value == _schemaLearningEnabled) return;
            ApplySchemaLearning(value);
            ScheduleSave();
        }
    }
    [ObservableProperty] private string _sessionStatus = "";
    private (string Key, string? Detail)? _localizedSessionStatus;
    public event EventHandler? ThemeChanged;
    public event EventHandler? LanguageChanged;
    public event EventHandler? LayoutChanged;
    /// <summary>Raised after <see cref="InitializeAsync"/> restored <see cref="WindowLayout"/>, before the panels.</summary>
    public event EventHandler? WindowLayoutRestored;
    public WindowPreferences? WindowLayout => _layout.Window;
    /// <summary>Open tabs keep their own choice. Restored and new tabs start with the last one.</summary>
    public ResultViewMode ResultView => _layout.ResultView;
    public double? AgentPanelWidth => _agentPanel.Preferences?.PanelWidth;
    public bool IsRestoringAgentPanel => _agentPanel.IsRestoring;

    public WorkspaceViewModel(WorkspaceService workspace, IWorkspaceSessionRepository sessions, IAutocompleteService? autocomplete = null, ILocalModelCatalog? modelCatalog = null,
        IKnowledgeCatalog? knowledgeCatalog = null,
        ILocalAiModelService? localModels = null, IAppUpdateService? updates = null, IRemoteModelSource? remoteModels = null, IMetadataCache? metadata = null,
        ILearnedSchemaOptOut? learnedSchemaOptOut = null, IAiCompletionProvider? aiCompletion = null, IWorkspaceFileService? workspaceFiles = null,
        Agents.AgentChatServicesFactory? agentChat = null, IConnectionProfileCredentialStatusProvider? credentialStatus = null,
        Agents.DesktopAgentWorkspaceContextSource? agentWorkspaceContext = null,
        Agents.AgentEditProposalStore? agentEditProposals = null,
        IAgentWorkspacePathProbe? agentPaths = null, IModelDirectoryService? modelDirectories = null,
        ILocalDirectoryLauncher? directoryLauncher = null, TimeProvider? timeProvider = null, ISnapdragonModelProvisioner? modelProvisioner = null)
    {
        _workspace = workspace;
        // Until a readable session is restored, the user's opt-out is unknown.
        _workspace.SchemaLearning?.SetCollectionEnabled(false);
        _explorer = new(this);
        _indexDrop = new(workspace, Roots, status => ExplorerStatus = status);
        _startup = new(workspace.Operations, credentialStatus, modelProvisioner);
        _timeProvider = timeProvider ?? TimeProvider.System;
        // P7-L06-HOST: both optional. The chat factory is only invoked when the agent panel is opened; the credential
        // status is read once in the background after startup, through the operation coordinator.
        _agentChatServices = agentChat;
        _agentPanel = new(this, agentChat, ScheduleSave);
        _agentEditors = new(Tabs, agentPaths, OpenTextFileAsync, tab => ActiveTab = tab);
        _agentWorkspaceContextAttachment = agentWorkspaceContext?.Attach(CaptureWorkspace);
        _agentProposalTextAttachment = agentEditProposals?.AttachTextResolver(_agentEditors.ResolveAgentProposalText);
        WorkspaceFileService = workspaceFiles;
        _workspace.OperationLocalizer = LocalizationViewModel.Current.ResolveOperationText;
        _workspace.SetLocalization(LocalizationViewModel.Current.Resolve);
        _localization.Language = _language;
        // Provider da IA explícita (Ctrl+;), opcional: sem ele — e é o caso enquanto o registro do pipeline ONNX não
        // existir na composição — o atalho continua reconhecido e cai no fallback da lista tradicional com o motivo,
        // nunca em silêncio e nunca inserindo texto.
        AiCompletion = aiCompletion;
        _sessions = sessions; Operations = new(workspace.Operations); Details = new ExplorerDetailsViewModel(workspace);
        _learnedSchemaOptOut = learnedSchemaOptOut;
        // Without a registered driver source, explorer write-through still feeds highlighting and names; remote loads stay unavailable.
        _ownsMetadata = metadata is null;
        Metadata = metadata ?? new MetadataCache(UnavailableMetadataSource.Instance);
        _tabOperations = new(this, _explorer, ScheduleSave, OnTabResultViewChosen);
        _files = new(this, _tabOperations.CreateTab, _tabOperations.Register, SetWorkspaceStatus, ScheduleSave, () => _disposed);
        Metadata.SetLocalization(LocalizationViewModel.Current.Resolve);
        Metadata.Changed += OnMetadataChanged;
        Updates = new(updates, workspace.Operations);
        AutocompleteService = autocomplete ?? new AutocompleteService();
        var effectiveCatalog = knowledgeCatalog ?? new KnowledgeCatalog([new LanguageCatalogSource(), new MetadataCatalogSource(Metadata)]);
        // Um único CompletionService serve a lista explícita e a sugestão automática: mesmo catálogo, mesmo
        // ranqueamento, mesmo sinal de uso. O que difere entre os dois provedores é apenas a política de disparo,
        // de confiança e de acesso a metadados.
        var completionService = new CompletionService(effectiveCatalog, new CompletionRanker(usage: CompletionUsage),
            new WorkspaceCompletionProfileResolver(() => Profiles));
        TraditionalCompletion = new TraditionalCompletionProvider(completionService);
        InlinePreemptiveCompletion = new TraditionalPreemptiveCompletionProvider(completionService);
        AutocompletePreferences = new(AutocompleteService, modelCatalog, ApplyAutocompleteSettingsAsync, localModels, remoteModels, workspace.Operations, modelDirectories, directoryLauncher);
        Roots.CollectionChanged += (_, _) => OnPropertyChanged(nameof(HasNoConnections));
        UuidPreferences = new(LocalizationViewModel.Current.Resolve("uuidBsonTitle"), allowInherit: false, () => UuidRepresentation, value => SetUuidRepresentationAsync(value ?? UuidRepresentation.Standard));
        IdentifierPreferences = new(() => UuidRepresentation, SetIdentifierModeAsync);
    }

    private readonly SemaphoreSlim _autocompleteSaveGate = new(1, 1);

    private async Task ApplyAutocompleteSettingsAsync(AutocompleteSettings settings)
    {
        await _autocompleteSaveGate.WaitAsync();
        try
        {
            var previous = _autocompleteSettings;
            try
            {
                await AutocompleteService.ConfigureAsync(settings);
                _autocompleteSettings = settings;
                await SaveSessionAsync();
            }
            catch
            {
                _autocompleteSettings = previous;
                await AutocompleteService.ConfigureAsync(previous);
                throw;
            }
        }
        finally { _autocompleteSaveGate.Release(); }
    }

    public async Task InitializeAsync()
    {
        if (_sessionIdentity is not null) SuspendSession();
        try
        {
            WorkspaceSession session;
            try
            {
                session = await _sessions.LoadSessionAsync();
            }
            catch
            {
                // Keep the explorer usable even when the session snapshot is unreadable, but do not start
                // profile-loading operations under an unknown language before the valid preference is restored.
                await ReloadProfilesAsync();
                throw;
            }
            Language = ApplicationLanguages.Normalize(session.Preferences.Language);
            await ReloadProfilesAsync();
            // Not awaited: the count is reported in the status bar whenever it arrives; startup never waits for it.
            CredentialRecoveryCheck = _startup.ReportCredentialRecoveryAsync(count => PendingCredentialRecoveryCount = count);
            _autocompleteSettings = session.Preferences.Autocomplete.Validate();
            // Invalid shortcuts fail here too, before writes are enabled, so no save path can replace the snapshot.
            KeyBindings = EditorKeyBindings.Resolve(session.Preferences.EditorKeyBindings);
            Commands = new EditorCommandDispatcher(KeyBindings);
            _keyBindings = session.Preferences.EditorKeyBindings;
            // Startup only reads preferences; the model is validated and loaded on the first AI request.
            await AutocompleteService.ConfigureAsync(_autocompleteSettings);
            AutocompletePreferences.Load(_autocompleteSettings);
            Theme = ThemeOptions.Any(option => option.Code == session.Preferences.Theme) ? session.Preferences.Theme : "Sistema";
            CodeFontSize = Math.Clamp(session.Preferences.CodeFontSize, 12, 20);
            ExplorerWidth = Math.Clamp(session.Preferences.ExplorerWidth, 200, 420);
            EditorRatio = Math.Clamp(session.Preferences.EditorRatio, .25, .75);
            RecoverDrafts = session.Preferences.RecoverDrafts;
            _excludedProfiles.UnionWith(session.Preferences.ExcludedProfileIds);
            foreach (var profileId in session.Preferences.SchemaSamplingProfileIds) Metadata.SetSchemaSamplingAllowed(profileId, true);
            _learnedSchemaOptOut?.ApplyPreferences(session.Preferences);
            _uuidOverrides.Restore(session.Preferences);
            UuidRepresentation = session.Preferences.UuidRepresentation;
            IdentifierMode = session.Preferences.IdentifierMode;
            _layout.Restore(session.Preferences);
            WindowLayoutRestored?.Invoke(this, EventArgs.Empty);
            WorkspaceRootPath = session.WorkspaceRootPath;
            if (!string.IsNullOrWhiteSpace(WorkspaceRootPath) && WorkspaceFileService is not null)
            {
                try { await SetWorkspaceFolderAsync(WorkspaceRootPath); }
                catch (Exception ex) { SetWorkspaceStatus(null, ex.Message); WorkspaceRootPath = session.WorkspaceRootPath; }
            }
            // After reopening the folder: opening one selects Files, but the restored session keeps the saved sidebar.
            SelectedSidebar = session.ActiveSidebar is "Files" ? "Files" : "Connections";
            UuidPreferences.Load(UuidRepresentation);
            IdentifierPreferences.Load(IdentifierMode);
            if (RecoverDrafts)
                foreach (var draft in session.Tabs.Where(d => !d.ContainsResultData && (d.ProfileId is null || !_excludedProfiles.Contains(d.ProfileId.Value))))
                {
                    var tab = _tabOperations.CreateTab();
                    tab.Restore(draft, Profiles.FirstOrDefault(p => p.Id == draft.ProfileId));
                    _tabOperations.Register(tab);
                }
            ActiveTab = Tabs.FirstOrDefault(t => t.Id == session.ActiveTabId) ?? Tabs.FirstOrDefault();
            InitializeAgentPanel(session.Preferences);
            ApplySchemaLearning(!session.Preferences.SchemaLearningDisabled);
            _sessionIdentity = new object();
            OnPropertyChanged(nameof(CanChangeSchemaLearning));
            if (Tabs.Count == 0) NewTab();
            if (session.Tabs.Length > 0) SetSessionStatus("draftsRecovered");
            else SessionStatus = string.Empty;
            LayoutChanged?.Invoke(this, EventArgs.Empty);
            if (_startup.StartModelProvisioning(() => AutocompletePreferences.EffectiveModelDirectory,
                    report => ModelProvisioningReport = report) is { } provisioning)
                ModelProvisioning = provisioning;
        }
        catch (Exception ex)
        {
            // Keep the unreadable snapshot intact; never silently overwrite it with an empty session.
            SuspendSession();
            SetSessionStatus("sessionRestoreFailed", ex.Message);
            if (Tabs.Count == 0) NewTab();
        }
    }

    private static string T(string key) => LocalizationViewModel.Current.Resolve(key);
    private static string F(string key, params object?[] args) => LocalizationViewModel.Current.Format(key, args);
    public ObservableCollection<ExplorerNodeViewModel> Roots { get; } = [];
    public ObservableCollection<ConnectionProfile> Profiles { get; } = [];
    [ObservableProperty] private ExplorerNodeViewModel? _selectedNode;
    [ObservableProperty] private string _search = "";
    [ObservableProperty] private string _explorerStatus = T("explorerOpenConnection");
    public bool HasNoConnections => Roots.Count == 0;
    public bool SnapshotAllowsRecovery(Guid profileId) => !_excludedProfiles.Contains(profileId);

    public void InvalidateEnvironment() => _explorer.InvalidateEnvironment();
    public Task ReloadProfilesAsync() => _explorer.ReloadProfilesAsync();
    public bool IsProfileConnected(ConnectionProfile profile) => _explorer.IsProfileConnected(profile);
    public Task OpenConnectionAsync(ConnectionProfile profile) => _explorer.OpenConnectionAsync(profile);
    public void Disconnect(ExplorerNodeViewModel node) => _explorer.Disconnect(node);
    public Task SelectInstanceAsync(ExplorerNodeViewModel node, string? host) => _explorer.SelectInstanceAsync(node, host);
    public Task DropExplorerIndexAsync(ExplorerNodeViewModel node) => _indexDrop.DropAsync(node);

    private void OnMetadataChanged(object? sender, MetadataChangedEventArgs e)
    {
        if (_disposed) return;
        void Refresh()
        {
            RefreshSyntaxContexts();
            foreach (var tab in Tabs) tab.NotifyMetadataChanged(e);
        }
        if (_context is null || SynchronizationContext.Current == _context) Refresh();
        else _context.Post(_ => Refresh(), null);
    }

    private void RefreshSyntaxContexts()
    {
        if (_disposed) return;
        foreach (var tab in Tabs) tab.RefreshSyntaxContext();
    }

    /// <summary>Per-connection opt-in for automatic schema sampling (names and types only), persisted additively.</summary>
    public async Task SetSchemaSamplingAllowedAsync(Guid profileId, bool allowed)
    {
        Metadata.SetSchemaSamplingAllowed(profileId, allowed);
        await SaveSessionAsync();
    }

    private void ApplySchemaLearning(bool enabled)
    {
        _workspace.SchemaLearning?.SetCollectionEnabled(enabled);
        SetProperty(ref _schemaLearningEnabled, enabled, nameof(SchemaLearningEnabled));
    }

    private void SuspendSession()
    {
        _sessionIdentity = null;
        ApplySchemaLearning(false);
        OnPropertyChanged(nameof(CanChangeSchemaLearning));
    }

    /// <summary>
    /// Per-connection opt-out of <em>serving</em> already-learned schema to the autocomplete catalog (L15), mirroring
    /// <see cref="SetSchemaSamplingAllowedAsync"/> exactly: update the in-memory decision first, then persist. A
    /// null <see cref="_learnedSchemaOptOut"/> (no host wired it) makes this a no-op besides the save, matching
    /// <see cref="SaveSessionAsync"/> writing an empty list in that case. There is no dedicated per-connection UI for
    /// this toggle yet — only the general <see cref="AutocompleteSettings.LearnedSchemaEnabled"/> switch has a
    /// screen — so today this is reachable only from tests and future callers, not from a menu.
    /// </summary>
    public async Task SetLearnedSchemaExcludedAsync(Guid profileId, bool excluded)
    {
        _learnedSchemaOptOut?.SetServingExcluded(profileId, excluded);
        await SaveSessionAsync();
    }

    partial void OnSelectedNodeChanged(ExplorerNodeViewModel? value) => _ = Details.SelectAsync(value);

    [RelayCommand]
    private async Task RefreshExplorerAsync()
    {
        try
        {
            if (SelectedNode is { } node)
            {
                await (node.CanExpand ? node : node.Parent ?? node).LoadAsync();
                await Details.SelectAsync(node);
            }
            else await ReloadProfilesAsync();
            _explorer.ApplySearch();
        }
        catch (Exception ex) { ExplorerStatus = DesktopOperationErrorMessages.Describe(ex); }
    }

    partial void OnSearchChanged(string value) => _explorer.ApplySearch();

    public ObservableCollection<WorkspaceTabViewModel> Tabs { get; } = [];
    [ObservableProperty] private WorkspaceTabViewModel? _activeTab;
    public bool HasActiveTab => ActiveTab is not null;
    public bool CanSetProfileRecovery => ActiveTab?.Profile is not null;

    public WorkspaceTabViewModel OpenScript(ExplorerNodeViewModel node, ExplorerScriptOperation operation) =>
        _tabOperations.OpenScript(node, operation);

    public Task OpenScriptHistoryAsync(ScriptHistoryEntry entry) => _tabOperations.OpenScriptHistoryAsync(entry);
    public void OpenConsoleHistory(ConsoleHistoryEntry entry) => _tabOperations.OpenConsoleHistory(entry);
    public void OpenDocumentInEditor(WorkspaceTabViewModel source, string json) => _tabOperations.OpenDocumentInEditor(source, json);
    public void OpenCollection(ExplorerNodeViewModel node) => _tabOperations.OpenCollection(node);
    public void RemoveTab(WorkspaceTabViewModel tab) => _tabOperations.RemoveTab(tab);

    [RelayCommand]
    private void NewTab() => _tabOperations.NewTab();

    public void BindActiveTab(ConnectionProfile profile, string database, string collection)
    {
        if (ActiveTab is null || ActiveTab.IsRunning) return;
        ActiveTab.Profile = profile; ActiveTab.Database = database; ActiveTab.Collection = collection;
        ActiveTab.IsConnected = IsProfileConnected(profile);
        UpdateProfileRecovery();
    }

    partial void OnActiveTabChanged(WorkspaceTabViewModel? value)
    {
        OnPropertyChanged(nameof(HasActiveTab)); OnPropertyChanged(nameof(CanSetProfileRecovery));
        UpdateProfileRecovery(); ScheduleSave();
        OnActiveTabChangedForAgent(value);
    }
    private void UpdateProfileRecovery()
    {
        var enabled = ActiveTab?.Profile is not { } profile || !_excludedProfiles.Contains(profile.Id);
        _updatingRecovery = true;
        RecoverActiveProfile = enabled;
        _updatingRecovery = false;
        OnPropertyChanged(nameof(CanSetProfileRecovery));
    }
    partial void OnRecoverActiveProfileChanged(bool value)
    {
        if (_updatingRecovery || ActiveTab?.Profile is not { } profile) return;
        if (value) _excludedProfiles.Remove(profile.Id); else _excludedProfiles.Add(profile.Id);
        ScheduleSave();
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ActiveAgentChat))]
    private bool _isAgentPanelOpen;

    public AgentChatViewModel? ActiveAgentChat => IsAgentPanelOpen ? _agentPanel.EnsureAgentChat() : null;

    public bool IsAgentPlatformComposed => _agentChatServices is not null;

    [RelayCommand]
    private void ToggleAgentPanel() => IsAgentPanelOpen = !IsAgentPanelOpen;

    public void InitializeAgentPanel(WorkspacePreferences preferences)
    {
        _copilotCliExecutablePath = preferences.CopilotCliExecutablePath;
        if (_agentChatServices?.CopilotCliConfiguration is { } cliConfiguration)
            cliConfiguration.ExecutablePath = _copilotCliExecutablePath;
        _agentPanel.Restore(preferences);
        OnPropertyChanged(nameof(ActiveAgentChat));
    }

    public async Task SaveCopilotCliExecutablePathAsync(string? executablePath)
    {
        await _copilotCliSaveGate.WaitAsync();
        try
        {
            var configuration = _agentChatServices?.CopilotCliConfiguration
                ?? throw new InvalidOperationException("Configuração da CLI Copilot indisponível.");
            var normalized = configuration.ValidateExecutablePath(executablePath);
            var previous = _copilotCliExecutablePath;
            _copilotCliExecutablePath = normalized;
            try { await SaveSessionAsync(); }
            catch
            {
                _copilotCliExecutablePath = previous;
                throw;
            }
            configuration.ExecutablePath = normalized;
        }
        finally { _copilotCliSaveGate.Release(); }
    }

    partial void OnIsAgentPanelOpenChanged(bool value)
    {
        if (value) _agentPanel.EnsureAgentChat();
        OnPropertyChanged(nameof(ActiveAgentChat));
        OnPanelPreferencesChanged();
    }

    internal AgentSettingsViewModel CreateProviderSettings() => _agentPanel.CreateProviderSettings();
    internal AgentPermissionsViewModel CreateProviderPermissions(AgentProviderOption provider) =>
        _agentPanel.CreateProviderPermissions(provider);
    internal void RefreshProviderSettings() => _agentPanel.RefreshProviderSettings();

    private void OnActiveTabChangedForAgent(WorkspaceTabViewModel? tab)
    {
        _agentPanel.OnWorkspaceContextChanged();
        OnPropertyChanged(nameof(ActiveAgentChat));
    }

    public AgentWorkspaceContext CaptureWorkspace() => WorkspaceAgentEditors.Capture(ActiveTab, WorkspaceRootPath);

    public string? WorkspaceFolder => WorkspaceRootPath;

    public IReadOnlyList<AgentConnectionChoice> ListConnections() =>
        Profiles.Select(static profile => new AgentConnectionChoice(profile.Id, profile.Name)).ToArray();

    public Task<IAgentBufferEditor?> OpenEditorAsync(string? targetPath, string? tabId) =>
        _agentEditors.OpenEditorAsync(targetPath, tabId);

    public void OnPanelPreferencesChanged() => _agentPanel.OnPanelPreferencesChanged();

    public ObservableCollection<WorkspaceFileNodeViewModel> WorkspaceFiles { get; } = [];
    [ObservableProperty] private string? _workspaceRootPath;
    [ObservableProperty] private WorkspaceFileNodeViewModel? _selectedWorkspaceFile;
    [ObservableProperty] private string _selectedSidebar = "Connections";
    private (string? Key, string? Detail) _workspaceStatus = ("workspaceChooseFolder", null);
    public bool HasWorkspace => !string.IsNullOrWhiteSpace(WorkspaceRootPath);
    public bool IsFilesSidebar => SelectedSidebar == "Files";
    public bool IsConnectionsSidebar => !IsFilesSidebar;
    public string OpenWorkspaceLabel => T(HasWorkspace ? "changeWorkspaceFolder" : "openFolder");
    public string WorkspaceStatus => _workspaceStatus.Key is { } key ? F(key, _workspaceStatus.Detail) : _workspaceStatus.Detail ?? string.Empty;

    private void SetWorkspaceStatus(string? key, string? detail = null)
    {
        _workspaceStatus = (key, detail);
        OnPropertyChanged(nameof(WorkspaceStatus));
    }
    partial void OnWorkspaceRootPathChanged(string? value)
    {
        OnPropertyChanged(nameof(HasWorkspace)); OnPropertyChanged(nameof(OpenWorkspaceLabel));
        _agentPanel.RefreshReadScope();
    }
    partial void OnSelectedSidebarChanged(string value)
    {
        OnPropertyChanged(nameof(IsFilesSidebar)); OnPropertyChanged(nameof(IsConnectionsSidebar)); ScheduleSave();
    }

    public Task SetWorkspaceFolderAsync(string path) =>
        _files.SetWorkspaceFolderAsync(path);

    public Task RefreshWorkspaceFolderAsync() =>
        _files.RefreshWorkspaceFolderAsync();

    public Task ExpandWorkspaceNodeAsync(WorkspaceFileNodeViewModel node) =>
        _files.ExpandWorkspaceNodeAsync(node);

    public void CloseWorkspaceFolder() =>
        _files.CloseWorkspaceFolder();

    public Task<WorkspaceTabViewModel> OpenTextFileAsync(string path) =>
        _files.OpenTextFileAsync(path);

    public void CreateUntitledTextFile() =>
        _files.CreateUntitledTextFile();

    public bool IsInsideWorkspace(string path) =>
        _files.IsInsideWorkspace(path);

    public Task CreateWorkspaceEntryAsync(string name, bool directory, WorkspaceFileNodeViewModel? selected) =>
        _files.CreateWorkspaceEntryAsync(name, directory, selected);

    public Task RenameWorkspaceNodeAsync(WorkspaceFileNodeViewModel node, string name) =>
        _files.RenameWorkspaceNodeAsync(node, name);

    public Task DeleteWorkspaceNodeAsync(WorkspaceFileNodeViewModel node) =>
        _files.DeleteWorkspaceNodeAsync(node);

    public void RecordWindowLayout(double width, double height, bool isMaximized)
    {
        if (_layout.UpdateWindow(width, height, isMaximized)) ScheduleSave();
    }

    public void RecordAgentPanelWidth(double width) => _agentPanel.Resize(width);

    private void OnTabResultViewChosen(object? sender, ResultViewMode mode)
    {
        if (_layout.UpdateResultView(mode)) ScheduleSave();
    }

    public UuidDisplayPolicy CaptureUuidPolicy() => _uuidOverrides.Capture(UuidRepresentation, IdentifierMode);

    public UuidRepresentation? GetProfileUuidRepresentation(Guid? profileId) => _uuidOverrides.Get(profileId);

    public async Task SetProfileUuidRepresentationAsync(Guid profileId, UuidRepresentation? value)
    {
        if (!_uuidOverrides.Update(profileId, value)) return;
        PublishUuidPolicy();
        await SaveSessionAsync();
    }

    public async Task SetIdentifierModeAsync(IdentifierRepresentationMode value)
    {
        if (!Enum.IsDefined(value)) throw new ArgumentOutOfRangeException(nameof(value), "Modo de identificador desconhecido.");
        IdentifierMode = value;
        await SaveSessionAsync();
    }

    partial void OnIdentifierModeChanged(IdentifierRepresentationMode value)
    {
        UuidPreferences.IsPreviewVisible = value != IdentifierRepresentationMode.ObjectId;
        PublishUuidPolicy();
    }

    public async Task SetUuidRepresentationAsync(UuidRepresentation value)
    {
        if (!Enum.IsDefined(value)) throw new ArgumentOutOfRangeException(nameof(value), "Representação UUID desconhecida.");
        UuidRepresentation = value;
        await SaveSessionAsync();
    }

    partial void OnUuidRepresentationChanged(UuidRepresentation value)
    {
        PublishUuidPolicy();
        IdentifierPreferences?.RefreshPreview();
    }

    private void PublishUuidPolicy()
    {
        var policy = CaptureUuidPolicy();
        foreach (var tab in Tabs) tab.UuidPolicy = policy;
    }

    partial void OnThemeChanged(string value) { ThemeChanged?.Invoke(this, EventArgs.Empty); ScheduleSave(); }

    partial void OnSessionStatusChanging(string value) => _localizedSessionStatus = null;

    internal void SetSessionStatus(string key, string? detail = null)
    {
        SessionStatus = detail is null ? T(key) : F(key, detail);
        _localizedSessionStatus = (key, detail);
    }

    partial void OnLanguageChanged(string value)
    {
        var normalized = ApplicationLanguages.Normalize(value);
        if (!string.Equals(value, normalized, StringComparison.Ordinal))
        {
            Language = normalized;
            return;
        }
        Localization.Language = normalized;
        foreach (var option in ThemeOptions) option.RefreshLanguage();
        if (_localizedSessionStatus is { } status) SetSessionStatus(status.Key, status.Detail);
        Operations.RefreshLanguage();
        Details.RefreshLanguage();
        foreach (var tab in Tabs) tab.RefreshLanguage();
        foreach (var tab in Tabs)
        {
            foreach (var item in tab.LocalizedConsoleHistory) item.RefreshLanguage();
            foreach (var item in tab.LocalizedConsoleResults) item.RefreshLanguage();
        }
        AutocompletePreferences.RefreshLanguage();
        OnPropertyChanged(nameof(OpenWorkspaceLabel));
        OnPropertyChanged(nameof(WorkspaceStatus));
        if (SelectedNode is null) ExplorerStatus = Roots.Count == 0 ? T("explorerOpenConnection") : T("expandDatabaseCollections");
        LanguageChanged?.Invoke(this, EventArgs.Empty);
        ScheduleSave();
    }
    partial void OnCodeFontSizeChanged(double value) { foreach (var tab in Tabs) tab.CodeFontSize = value; ScheduleSave(); }
    partial void OnExplorerWidthChanged(double value) => ScheduleSave();
    partial void OnEditorRatioChanged(double value) => ScheduleSave();
    partial void OnRecoverDraftsChanged(bool value) => ScheduleSave();

    private void ScheduleSave()
    {
        if (_sessionIdentity is not { } identity || _disposed) return;
        _debounce?.Cancel();
        _debounce?.Dispose();
        _debounce = new CancellationTokenSource();
        _ = SaveAfterDelayAsync(identity, _debounce.Token);
    }
    private async Task SaveAfterDelayAsync(object identity, CancellationToken cancellationToken)
    {
        try
        {
            await Task.Delay(TimeSpan.FromMilliseconds(750), _timeProvider, cancellationToken);
            if (ReferenceEquals(identity, _sessionIdentity)) await SaveSessionCoreAsync(identity);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { }
        catch (Exception ex)
        {
            if (ReferenceEquals(identity, _sessionIdentity)) SetSessionStatus("draftNotSaved", ex.Message);
        }
    }

    public Task SaveSessionAsync() => SaveSessionCoreAsync(_sessionIdentity);

    private async Task SaveSessionCoreAsync(object? identity)
    {
        if (identity is null) throw new InvalidOperationException(T("sessionNotLoaded"));
        await _saveGate.WaitAsync();
        try
        {
            if (!ReferenceEquals(identity, _sessionIdentity)) throw new InvalidOperationException(T("sessionNotLoaded"));
            var session = new WorkspaceSession
            {
                ActiveTabId = ActiveTab?.Id,
                WorkspaceRootPath = WorkspaceRootPath,
                ActiveSidebar = SelectedSidebar,
                Preferences = new WorkspacePreferences { Autocomplete = _autocompleteSettings, Theme = Theme, Language = ApplicationLanguages.Normalize(Language), CodeFontSize = CodeFontSize, ExplorerWidth = ExplorerWidth, EditorRatio = EditorRatio, RecoverDrafts = RecoverDrafts, ExcludedProfileIds = _excludedProfiles.ToArray(),
                    UuidRepresentation = UuidRepresentation, ProfileUuidRepresentations = _uuidOverrides.Snapshot(), IdentifierMode = IdentifierMode,
                    SchemaSamplingProfileIds = Metadata.SchemaSamplingProfiles.ToArray(),
                    SchemaLearningDisabled = !SchemaLearningEnabled,
                    LearnedSchemaExcludedProfileIds = _learnedSchemaOptOut?.ExcludedProfiles.ToArray() ?? [], EditorKeyBindings = _keyBindings,
                    AgentPanel = _agentPanel.Preferences, CopilotCliExecutablePath = _copilotCliExecutablePath,
                    Window = _layout.Window, ResultView = _layout.PersistedResultView },
                Tabs = Tabs.Select(t => t.Snapshot()).ToArray()
            };
            await _sessions.SaveSessionAsync(WorkspaceSessionPersistencePolicy.Prepare(session));
            if (ReferenceEquals(identity, _sessionIdentity))
                SetSessionStatus(session.Preferences.RecoverDrafts ? "draftsUpdated" : "draftRecoveryDisabled");
        }
        catch (Exception ex)
        {
            if (ReferenceEquals(identity, _sessionIdentity)) SetSessionStatus("draftNotSaved", ex.Message);
            throw;
        }
        finally { _saveGate.Release(); }
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _startup.Dispose();
        Operations.Dispose();
        Updates.Dispose();
        _debounce?.Cancel(); _debounce?.Dispose();
        foreach (var root in Roots) root.Invalidate();
        Details.Clear();
        _tabOperations.DisposeTabs();
        _ = _agentPanel.DisposeAsync().AsTask();
        _agentWorkspaceContextAttachment?.Dispose();
        _agentProposalTextAttachment?.Dispose();
        Metadata.Changed -= OnMetadataChanged;
        if (_ownsMetadata && Metadata is IDisposable metadata) metadata.Dispose();
        _saveGate.Dispose();
        _files.Dispose();
    }
}
