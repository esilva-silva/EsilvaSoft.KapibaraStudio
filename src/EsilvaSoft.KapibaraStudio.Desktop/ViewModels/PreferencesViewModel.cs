using System.ComponentModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;

namespace EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

public enum PreferencesSection { General, Appearance, Identifiers, Autocomplete, LocalAgent, Models, Hardware, Providers }

public sealed partial class PreferenceLink(PreferencesSection section, string label, string group, string? target, bool selected) : ObservableObject
{
    public PreferencesSection Section { get; } = section;
    public string Label { get; } = label;
    public string Group { get; } = group;
    public string? Target { get; } = target;
    public bool ShowGroup => Group.Length > 0;
    [ObservableProperty] private bool _selected = selected;
}

public sealed partial class PreferencesViewModel : ObservableObject, IDisposable
{
    private sealed record Page(PreferencesSection Id, string Group, string Title, string Hint, params string[] Settings);

    // Index translated labels only. Searching must not construct a provider or load the model catalog.
    private static readonly Page[] Pages =
    [
        new(PreferencesSection.General, "prefApp", "prefGeneral", "prefGeneralHint", "language", "theme"),
        new(PreferencesSection.Appearance, "prefApp", "appearanceDrafts", "prefAppearanceHint",
            "prefFont", "recoverDrafts", "recoverConnectionDrafts", "draftsSensitiveNote"),
        new(PreferencesSection.Identifiers, "prefApp", "prefIds", "prefIdsHint", "identifierModeTitle", "uuidBsonTitle"),
        new(PreferencesSection.Autocomplete, "prefEditor", "normalAutocompleteSection", "normalAutocompleteNote",
            "enableAutocomplete", "useLocalDictionary", "acceptPartialTab", "openOnTrigger", "enterAccepts",
            "useResultFields", "useEditorHistoryContext", "inlineDelay", "enableAiAutocomplete", "useInputContext"),
        new(PreferencesSection.LocalAgent, "prefAI", "prefAgent", "prefAgentHint", "useLocalModelAssistant",
            "localAgentModel", "agentProfile", "agentModelIdleTimeout"),
        new(PreferencesSection.Models, "prefAI", "prefModels", "prefModelsHint", "modelsDirectory", "model",
            "downloadModel", "modelState", "testModel"),
        new(PreferencesSection.Hardware, "prefAI", "prefHardware", "prefHardwareHint", "hardware", "detected",
            "estimationProfile", "gpuProfile", "gpuMemory", "contextTokens", "maximumGeneratedTokens", "modelIdleTimeout"),
        new(PreferencesSection.Providers, "prefAI", "prefProviders", "prefProvidersHint", "agentSettingsProviders",
            "agentSettingsDestination", "agentSettingsAuth", "agentSettingsModels", "agentSettingsCapabilities",
            "agentSettingsAvailability", "agentCopilotCliPathLabel", "agentTestConnection", "agentAuthApiKey", "agentPermissionsTitle")
    ];

    private static string T(string key) => LocalizationViewModel.Current.Resolve(key);
    private Page Current => Pages.First(p => p.Id == Section);
    public string Title => T(Current.Title);
    public string Description => T(Current.Hint);
    public bool IsLocal => Section is PreferencesSection.Autocomplete or PreferencesSection.LocalAgent
        or PreferencesSection.Models or PreferencesSection.Hardware;
    public bool IsModels => Section == PreferencesSection.Models;
    public bool IsProviders => Section == PreferencesSection.Providers;
    public string SaveHint => HasChanges ? T("prefPending") :
        T(IsLocal ? "prefSaveHint" : IsProviders ? "prefProviderSave" : "prefAuto");
    public bool NoMatches => Links.Count == 0;
    public bool HasSearch => !string.IsNullOrWhiteSpace(Search);
    public WorkspaceViewModel Workspace { get; }
    // Avalonia clears selection temporarily when attaching or rebuilding a ComboBox.
    public Core.ApplicationLanguage? Language
    {
        get => Workspace.Languages.FirstOrDefault(item => item.Code == Workspace.Language);
        set { if (value is not null) Workspace.Language = value.Code; }
    }
    public WorkspaceThemeOption? Theme
    {
        get => Workspace.ThemeOptions.FirstOrDefault(item => item.Code == Workspace.Theme);
        set { if (value is not null) Workspace.Theme = value.Code; }
    }
    public AutocompleteSettingsViewModel Local { get; }
    public AgentSettingsViewModel Providers => _providers ??= Workspace.CreateProviderSettings();
    private AgentSettingsViewModel? _providers;
    private bool _discovered;
    private bool _catalogRequested;
    private bool _disposed;
    internal bool SessionChanged { get; private set; }

    private void WorkspaceChanged(object? sender, PropertyChangedEventArgs args)
    {
        if (args.PropertyName == nameof(Workspace.Theme)) OnPropertyChanged(nameof(Theme));
        if (args.PropertyName == nameof(Workspace.Language)) OnPropertyChanged(nameof(Language));
        if (args.PropertyName is nameof(Workspace.Theme) or nameof(Workspace.Language) or nameof(Workspace.CodeFontSize)
            or nameof(Workspace.RecoverDrafts) or nameof(Workspace.RecoverActiveProfile) or nameof(Workspace.IdentifierMode)
            or nameof(Workspace.UuidRepresentation)) SessionChanged = true;
    }

    [ObservableProperty] private string _search = "";
    [ObservableProperty, NotifyPropertyChangedFor(nameof(NoMatches))]
    private IReadOnlyList<PreferenceLink> _links = [];
    [ObservableProperty, NotifyPropertyChangedFor(nameof(SaveHint))] private bool _hasChanges;
    [ObservableProperty] private PreferencesSection _section;

    public PreferencesViewModel(WorkspaceViewModel workspace, PreferencesSection section = PreferencesSection.General)
        : this(workspace, section, workspace.AutocompletePreferences, null)
    {
        Local.Load(workspace.AutocompleteService.Settings);
        HasChanges = false;
    }

    internal PreferencesViewModel(WorkspaceViewModel workspace, PreferencesSection section,
        AutocompleteSettingsViewModel local, AgentSettingsViewModel? providers)
    {
        Workspace = workspace;
        Local = local;
        _providers = providers;
        _section = section;
        workspace.IdentifierPreferences.RefreshLanguage();
        workspace.UuidPreferences.RefreshLanguage();
        workspace.IdentifierPreferences.Load(workspace.IdentifierMode);
        workspace.UuidPreferences.Load(workspace.UuidRepresentation);
        workspace.UuidPreferences.IsPreviewVisible = workspace.IdentifierMode != Core.IdentifierRepresentationMode.ObjectId;
        Local.BeginEditing();
        Local.PropertyChanged += LocalChanged;
        workspace.PropertyChanged += WorkspaceChanged;
        workspace.LanguageChanged += LanguageChanged;
        RebuildLinks();
    }

    private void LocalChanged(object? sender, PropertyChangedEventArgs args)
    {
        if (args.PropertyName is not (nameof(Local.Status) or nameof(Local.DownloadProgress) or nameof(Local.DownloadPercent)))
            HasChanges = Local.HasPendingChanges;
    }

    public async Task ActivateAsync()
    {
        if (!_discovered && Section is (PreferencesSection.Models or PreferencesSection.Hardware or PreferencesSection.LocalAgent))
        {
            _discovered = true;
            await Local.OpenedAsync();
        }
        if (!_disposed && IsModels && !_catalogRequested)
        {
            _catalogRequested = true;
            await Local.LoadRemoteModelsIfNeededAsync();
        }
    }

    partial void OnSearchChanged(string value)
    {
        OnPropertyChanged(nameof(HasSearch));
        RebuildLinks();
    }

    partial void OnSectionChanged(PreferencesSection value) => Refresh();

    private void LanguageChanged(object? sender, EventArgs args)
    {
        Workspace.IdentifierPreferences.RefreshLanguage();
        Workspace.UuidPreferences.RefreshLanguage();
        _providers?.RefreshLanguage();
        RebuildLinks();
        Refresh();
    }

    private void Refresh()
    {
        foreach (var link in Links) link.Selected = link.Section == Section && link.Target is null;
        OnPropertyChanged(nameof(Title));
        OnPropertyChanged(nameof(Description));
        OnPropertyChanged(nameof(IsLocal));
        OnPropertyChanged(nameof(IsModels));
        OnPropertyChanged(nameof(IsProviders));
        OnPropertyChanged(nameof(SaveHint));
    }

    private void RebuildLinks()
    {
        var results = new List<PreferenceLink>();
        var previous = "";
        var query = Search?.Trim() ?? "";
        bool Match(string text) => CultureInfo.InvariantCulture.CompareInfo.IndexOf(text, query,
            CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0;
        foreach (var page in Pages)
        {
            var title = T(page.Title);
            if (query.Length == 0 || Match(title))
            {
                results.Add(new(page.Id, title, previous == page.Group ? "" : T(page.Group), null, Section == page.Id));
                previous = page.Group;
            }
            if (query.Length == 0) continue;
            foreach (var key in page.Settings)
            {
                var label = T(key);
                var terms = key switch
                {
                    "identifierModeTitle" => "ObjectId BSON",
                    "uuidBsonTitle" => "UUID CSUUID Binary BSON",
                    "hardware" => "CPU GPU NPU DirectML",
                    "agentSettingsProviders" => "Copilot",
                    "contextTokens" or "maximumGeneratedTokens" => "tokens",
                    _ => ""
                };
                if (!Match(label) && !Match(terms)) continue;
                results.Add(new(page.Id, label, previous == page.Title ? "" : title, key, false));
                previous = page.Title;
            }
        }
        Links = results;
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        Workspace.PropertyChanged -= WorkspaceChanged;
        Workspace.LanguageChanged -= LanguageChanged;
        Local.PropertyChanged -= LocalChanged;
        Local.TestCommand.Cancel();
        Local.RefreshModelsCommand.Cancel();
        Local.DetectHardwareCommand.Cancel();
        Local.LoadRemoteModelsCommand.Cancel();
        // Downloads belong to the workspace operation service and survive the window.
        if (_providers is not null)
        {
            _providers.ApiKey = "";
            _providers.Dispose();
            Workspace.RefreshProviderSettings();
        }
    }
}
