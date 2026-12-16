using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Desktop.Agents;

namespace EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

/// <summary>Edits the persistent, provider-scoped permissions. Provider grants remain bounded by AgentModePolicy.</summary>
public sealed partial class AgentPermissionsViewModel : ObservableObject
{
    private static LocalizationViewModel Text => LocalizationViewModel.Current;

    public const string SectionDataSending = "data";
    public const string SectionWorkspace = "workspace";
    public const string SectionTools = "tools";
    public const string SectionAutomaticContext = "context";
    public const string SectionConfirmations = "confirm";
    public const string SectionPrivacy = "privacy";
    public const string SectionAuthorization = "authorization";
    private readonly IAgentProviderPermissionsRepository? _repository;
    private readonly IAgentConversationRepository? _conversations;
    private readonly string _providerId;
    private long _revision;

    public AgentPermissionsViewModel(IAgentProviderPermissionsRepository? repository, IAgentConversationRepository? conversations,
        string providerId, string providerName, string? workspace, IReadOnlyList<AgentConnectionChoice> connections,
        bool productToolsAvailable, TimeProvider? clock, string? section = null, bool? hasWorkspaceFolder = null)
    {
        _repository = repository;
        _conversations = conversations;
        _providerId = providerId;
        ProviderName = providerName;
        _workspacePath = workspace;
        ProductToolsAvailable = productToolsAvailable;
        // Callers validate the folder with the chat's path probe; without that answer an open path counts as present.
        _hasWorkspaceFolder = hasWorkspaceFolder ?? workspace is not null;
        var supportsMongoDocumentReads = providerId is AgentProviderIds.GitHubCopilotSubscription or AgentProviderIds.ClaudeCodeSubscription or LocalAgentProvider.Id;
        foreach (var connection in connections.OrderBy(static item => item.Name, StringComparer.CurrentCultureIgnoreCase))
            Connections.Add(new AgentConnectionPermissionItem(connection.Id, connection.Name, true, OnConnectionSelectionChanged));
        foreach (var tool in AgentProductToolNames.ReadTools.Where(tool =>
                     tool != AgentProductToolNames.GetCollectionSchema &&
                     (supportsMongoDocumentReads || !AgentProductToolNames.IsMongoDocumentRead(tool))))
            ReadTools.Add(new AgentProductToolPermissionItem(tool, Text.Format("agentPermissionsReadTool", tool), false, OnReadToolSelectionChanged));
        _permissions = AgentProviderPermissions.Default(providerId);
        Sections.Add(new(SectionDataSending, "agentPermissionsData", "agentPermissionsDataHint"));
        Sections.Add(new(SectionWorkspace, "agentPermissionsWorkspace", "agentPermissionsWorkspaceHint"));
        Sections.Add(new(SectionTools, "agentPermissionsTools", "agentPermissionsToolsHint"));
        Sections.Add(new(SectionAutomaticContext, "agentPermissionsAutoContextSection", "agentPermissionsAutoContextHint"));
        Sections.Add(new(SectionConfirmations, "agentPermissionsConfirmations", "agentPermissionsConfirmHint"));
        Sections.Add(new(SectionPrivacy, "agentPermissionsPrivacy", "agentPermissionsPrivacyHint"));
        if (ShowExternalDestinationConsent)
            Sections.Add(new(SectionAuthorization, "agentPermissionsAuthorization", "agentPermissionsAuthorizationHint"));
        SelectSection(section);
        RefreshToolAvailability();
        LoadTask = LoadAsync();
    }

    private readonly bool _hasWorkspaceFolder;

    // ---- Navigation: same structure as Preferences, one category visible at a time. ----

    public ObservableCollection<AgentPermissionsSectionItem> Sections { get; } = [];
    public AgentPermissionsSectionItem? SelectedSection { get; private set; }
    public string SelectedSectionKey => SelectedSection?.Key ?? SectionDataSending;
    public bool IsDataSectionSelected => SelectedSectionKey == SectionDataSending;
    public bool IsWorkspaceSectionSelected => SelectedSectionKey == SectionWorkspace;
    public bool IsToolsSectionSelected => SelectedSectionKey == SectionTools;
    public bool IsAutomaticContextSectionSelected => SelectedSectionKey == SectionAutomaticContext;
    public bool IsConfirmationsSectionSelected => SelectedSectionKey == SectionConfirmations;
    public bool IsPrivacySectionSelected => SelectedSectionKey == SectionPrivacy;
    public bool IsAuthorizationSectionSelected => SelectedSectionKey == SectionAuthorization;

    public void SelectSection(string? key)
    {
        var target = Sections.FirstOrDefault(item => item.Key == key) ?? Sections[0];
        if (ReferenceEquals(target, SelectedSection)) return;
        SelectedSection = target;
        foreach (var item in Sections) item.IsSelected = ReferenceEquals(item, target);
        foreach (var name in new[] { nameof(SelectedSection), nameof(SelectedSectionKey), nameof(IsDataSectionSelected),
                     nameof(IsWorkspaceSectionSelected), nameof(IsToolsSectionSelected), nameof(IsAutomaticContextSectionSelected),
                     nameof(IsConfirmationsSectionSelected), nameof(IsPrivacySectionSelected), nameof(IsAuthorizationSectionSelected) })
            OnPropertyChanged(name);
    }

    // ---- Effective tool availability, computed by the same policy that plans every turn. ----

    public ObservableCollection<AgentToolAvailabilityItem> ToolAvailability { get; } = [];
    public string ToolAvailabilitySummary => Text.Format("agentToolsAvailabilitySummary",
        ToolAvailability.Count(static item => item.IsAvailable), ToolAvailability.Count);
    public bool ShowAvailabilityConsentNotice => ShowExternalDestinationConsent && !HasConsent;

    private void RefreshToolAvailability()
    {
        var permissions = _permissions;
        if (!permissions.IsWellFormed) return;
        var facts = new AgentPlatformFacts(_hasWorkspaceFolder, ProductToolsAvailable, ShowNativeToolOptions);
        // Consent is reported separately (ShowAvailabilityConsentNotice): here it would hide every other reason.
        var plan = AgentModePolicy.Plan(AgentOperationMode.Agent, permissions, facts, requireExternalDestinationConsent: false);
        var items = new List<AgentToolAvailabilityItem>();
        var enabled = new HashSet<string>(permissions.EnabledReadTools ?? [], StringComparer.Ordinal);
        foreach (var tool in ReadTools)
        {
            var available = plan.ProductTools.Contains(tool.Name, StringComparer.Ordinal);
            items.Add(Item(tool.Name, available, available ? Text.Resolve("agentToolReadAvailable")
                : !ProductToolsAvailable ? Text.Resolve("agentToolReasonNoChannel")
                : !enabled.Contains(tool.Name) ? Text.Resolve("agentToolReasonNotSelected")
                : tool.Name == AgentProductToolNames.GetCachedSchema ? Requires("agentPermissionsSendSchema")
                : tool.Name == AgentProductToolNames.GetWorkspaceContext ? Requires("agentPermissionsSendMetadata")
                : Requires("agentPermissionsSendMongoDocuments")));
        }

        var activeTarget = AgentModePolicy.CanProposeToActiveFile(permissions);
        var workspaceTarget = AgentModePolicy.CanProposeToWorkspaceFiles(permissions, facts);
        var workspaceWanted = permissions.EditProposals.OtherWorkspaceFiles && permissions.DataSending.WorkspaceFiles &&
            permissions.Workspace.UseFilesFolder;
        var proposal = plan.ProductTools.Contains(AgentProductToolNames.ProposeFileEdit, StringComparer.Ordinal);
        items.Add(Item(AgentProductToolNames.ProposeFileEdit, proposal, proposal
            ? Text.Resolve(activeTarget && workspaceTarget ? "agentToolProposeBoth"
                : !activeTarget ? "agentToolProposeWorkspace"
                : workspaceWanted && !_hasWorkspaceFolder ? "agentToolProposeActiveNoFolder" : "agentToolProposeActive")
            : !ProductToolsAvailable ? Text.Resolve("agentToolReasonNoChannel")
            : workspaceWanted && !_hasWorkspaceFolder ? Text.Resolve("agentToolReasonNoFolder")
            : !permissions.EditProposals.ActiveFile && !permissions.EditProposals.OtherWorkspaceFiles ? Requires("agentPermissionsEditActive")
            : permissions.EditProposals.ActiveFile ? Requires("agentPermissionsSendActive")
            : !permissions.DataSending.WorkspaceFiles ? Requires("agentPermissionsSendWorkspace")
            : Requires("agentPermissionsUseWorkspace")));

        if (ShowFileCreation)
        {
            var create = plan.ProductTools.Contains(AgentProductToolNames.CreateWorkspaceFile, StringComparer.Ordinal);
            items.Add(Item(AgentProductToolNames.CreateWorkspaceFile, create, create ? Text.Resolve("agentToolCreateAvailable")
                : !ProductToolsAvailable ? Text.Resolve("agentToolReasonNoChannel")
                : !permissions.NativeFileWrite ? Requires("agentPermissionsCreateFile")
                : !permissions.Workspace.UseFilesFolder ? Requires("agentPermissionsUseWorkspace")
                : !_hasWorkspaceFolder ? Text.Resolve("agentToolReasonNoFolder")
                : Text.Resolve("agentToolReasonInvalidExclusion")));
        }

        if (ShowNativeToolOptions)
        {
            var exclusions = permissions.Workspace.EffectiveExclusions;
            foreach (var tool in AgentProductToolNames.NativeFileReadTools)
            {
                var available = plan.NativeTools.Contains(tool, StringComparer.Ordinal);
                items.Add(Item(tool, available, available ? Text.Resolve("agentToolReadAvailable")
                    : !permissions.NativeFileRead ? Requires("agentPermissionsReadFiles")
                    : !permissions.DataSending.WorkspaceFiles ? Requires("agentPermissionsSendWorkspace")
                    : !permissions.Workspace.UseFilesFolder ? Requires("agentPermissionsUseWorkspace")
                    : !_hasWorkspaceFolder ? Text.Resolve("agentToolReasonNoFolder")
                    : !exclusions.All(AgentWorkspaceExclusions.IsValidPattern) ? Text.Resolve("agentToolReasonInvalidExclusion")
                    : tool == AgentProductToolNames.NativeGrep && exclusions.Count > 0 ? Text.Resolve("agentToolReasonGrepExclusions")
                    : Text.Resolve("agentToolReasonNoChannel")));
            }
            foreach (var (tools, granted, key) in new[]
                     {
                         (AgentProductToolNames.NativeCommandTools, permissions.NativeCommandExecution, "agentPermissionsRunCommands"),
                         (AgentProductToolNames.NativeNetworkTools, permissions.NativeNetwork, "agentPermissionsNetwork"),
                     })
            {
                foreach (var tool in tools)
                {
                    var available = plan.NativeTools.Contains(tool, StringComparer.Ordinal);
                    items.Add(Item(tool, available, available ? Text.Resolve("agentToolNativeApproval")
                        : !granted ? Requires(key) : Text.Resolve("agentToolReasonNoChannel")));
                }
            }
        }

        ToolAvailability.Clear();
        foreach (var item in items) ToolAvailability.Add(item);
        OnPropertyChanged(nameof(ToolAvailabilitySummary));
        OnPropertyChanged(nameof(ShowAvailabilityConsentNotice));

        static AgentToolAvailabilityItem Item(string name, bool available, string detail) =>
            new(name, available, Text.Resolve(available ? "agentToolAvailable" : "agentToolUnavailable"), detail);
        static string Requires(string labelKey) => Text.Format("agentToolReasonRequires", Text.Resolve(labelKey));
    }

    private AgentProviderPermissions _permissions;
    private bool _loadFailed;
    public Task LoadTask { get; }
    public string ProviderName { get; }
    private readonly string? _workspacePath;
    public string WorkspacePath => _workspacePath ?? Text.Resolve("agentPermissionsNoWorkspace");
    public bool ShowMongoDocumentConsent => _providerId is AgentProviderIds.GitHubCopilotSubscription or AgentProviderIds.ClaudeCodeSubscription or LocalAgentProvider.Id;
    public bool ShowFileCreation => _providerId is AgentProviderIds.GitHubCopilotSubscription or AgentProviderIds.ClaudeCodeSubscription or LocalAgentProvider.Id;
    public bool ShowNativeToolOptions => _providerId is not (AgentProviderIds.GitHubCopilotSubscription or LocalAgentProvider.Id);
    public bool ShowExternalDestinationConsent => _providerId != LocalAgentProvider.Id;
    public bool ProductToolsAvailable { get; }
    private string _status = Text.Resolve("agentPermissionsLoading");
    private string? _localizedStatusKey = "agentPermissionsLoading";
    public string Status
    {
        get => _status;
        private set { _localizedStatusKey = null; _status = value; }
    }
    public bool IsBusy { get; private set; }
    private bool _canEdit;
    public bool CanEdit => _canEdit && !IsBusy;
    public bool CanSave => CanEdit && _repository is not null && _permissions.IsWellFormed && IsToolCallLimitValid;
    public bool ShowToolCallLimit => _providerId is AgentProviderIds.GitHubCopilotSubscription or LocalAgentProvider.Id;
    private string _toolCallLimitText = AgentProviderPermissions.DefaultMaximumToolCallsPerTurn.ToString(CultureInfo.InvariantCulture);
    public string ToolCallLimitText
    {
        get => _toolCallLimitText;
        set
        {
            if (!CanEdit || _toolCallLimitText == value) return;
            _toolCallLimitText = value ?? string.Empty;
            OnPropertyChanged();
            OnPropertyChanged(nameof(IsToolCallLimitValid));
            OnPropertyChanged(nameof(CanSave));
            NotifyCommandStates();
        }
    }
    public bool IsToolCallLimitValid => TryParseToolCallLimit(out _);
    private bool TryParseToolCallLimit(out int? limit)
    {
        limit = null;
        var text = _toolCallLimitText.Trim();
        if (text.Length == 0) return true;
        if (!int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var parsed) || parsed <= 0) return false;
        limit = parsed;
        return true;
    }
    public bool CanDeleteHistory => CanEdit && _conversations is not null;
    public bool CanRetryLoad => _loadFailed && !IsBusy && !_canEdit && _repository is not null;
    public bool IsConfirmingHistoryDelete { get; private set; }
    public ObservableCollection<AgentConnectionPermissionItem> Connections { get; } = [];
    public bool HasConnections => Connections.Count > 0;
    public ObservableCollection<AgentProductToolPermissionItem> ReadTools { get; } = [];
    public bool AutomaticActiveFile { get => _permissions.AutomaticContext.ActiveFile; set => Change(p => p with { AutomaticContext = p.AutomaticContext with { ActiveFile = value } }); }
    public bool AutomaticTabMetadata { get => _permissions.AutomaticContext.TabMetadata; set => Change(p => p with { AutomaticContext = p.AutomaticContext with { TabMetadata = value } }); }
    public bool LimitConnections
    {
        get => _permissions.ConnectionScope == AgentConnectionScope.Selected;
        set
        {
            if (!CanEdit || value == LimitConnections) return;
            var selected = value ? Connections.Where(static item => item.IsSelected).Select(static item => item.Id).ToArray() : _permissions.SelectedConnectionIds;
            Change(p => p with { ConnectionScope = value ? AgentConnectionScope.Selected : AgentConnectionScope.All, SelectedConnectionIds = selected });
        }
    }
    public bool HasConsent => _permissions.HasExternalDestinationConsent;
    public string ConsentStatusText => Text.Resolve(HasConsent ? "agentPermissionsConsentActive" : "agentPermissionsNoConsent");
    public string ProductToolsStatus => ProductToolsAvailable
        ? Text.Format("agentPermissionsToolsReadOnly", string.Join(", ", ReadTools.Select(static tool => tool.Name)))
        : Text.Resolve("agentPermissionsToolsUnavailable");
    internal void RefreshLanguage()
    {
        if (_workspacePath is null) OnPropertyChanged(nameof(WorkspacePath));
        OnPropertyChanged(nameof(ConsentStatusText));
        OnPropertyChanged(nameof(ProductToolsStatus));
        foreach (var tool in ReadTools)
            tool.SetDisplayName(Text.Format("agentPermissionsReadTool", tool.Name));
        foreach (var item in Sections) item.Relocalize();
        RefreshToolAvailability();
        if (_localizedStatusKey is { } key)
        {
            _status = Text.Resolve(key);
            OnPropertyChanged(nameof(Status));
        }
    }
    public string DeleteHistoryConfirmation => Text.Format("agentPermissionsConfirmDeleteHistory", ProviderName);
    public bool ActiveFile { get => _permissions.DataSending.ActiveFile; set => Change(p => p with { DataSending = p.DataSending with { ActiveFile = value } }); }
    public bool WorkspaceFiles { get => _permissions.DataSending.WorkspaceFiles; set => Change(p => p with { DataSending = p.DataSending with { WorkspaceFiles = value } }); }
    public bool ExternalAttachments { get => _permissions.DataSending.ExternalAttachments; set => Change(p => p with { DataSending = p.DataSending with { ExternalAttachments = value } }); }
    public bool TabMetadata { get => _permissions.DataSending.TabMetadata; set => Change(p => p with { DataSending = p.DataSending with { TabMetadata = value } }); }
    public bool InferredSchema { get => _permissions.DataSending.InferredSchema; set => Change(p => p with { DataSending = p.DataSending with { InferredSchema = value } }); }
    public bool MongoDocuments { get => _permissions.DataSending.MongoDocuments; set => Change(p => p with { DataSending = p.DataSending with { MongoDocuments = value } }); }
    public bool UseWorkspace { get => _permissions.Workspace.UseFilesFolder; set => Change(p => p with { Workspace = p.Workspace with { UseFilesFolder = value } }); }
    public bool NativeFileRead { get => _permissions.NativeFileRead; set => Change(p => p with { NativeFileRead = value }); }
    public bool NativeCommandExecution { get => _permissions.NativeCommandExecution; set => Change(p => p with { NativeCommandExecution = value }); }
    public bool NativeFileWrite { get => _permissions.NativeFileWrite; set => Change(p => p with { NativeFileWrite = value }); }
    public bool NativeNetwork { get => _permissions.NativeNetwork; set => Change(p => p with { NativeNetwork = value }); }
    public bool EditActiveFile { get => _permissions.EditProposals.ActiveFile; set => Change(p => p with { EditProposals = p.EditProposals with { ActiveFile = value } }); }
    public bool EditOtherFiles { get => _permissions.EditProposals.OtherWorkspaceFiles; set => Change(p => p with { EditProposals = p.EditProposals with { OtherWorkspaceFiles = value } }); }
    public bool KeepHistory { get => _permissions.KeepHistory; set => Change(p => p with { KeepHistory = value }); }
    public bool ConfirmMongoReads { get => Has(AgentConfirmationCategories.MongoMetadataRead); set => Confirm(AgentConfirmationCategories.MongoMetadataRead, value); }
    public bool ConfirmMongoDocumentReads { get => Has(AgentConfirmationCategories.MongoDocumentRead); set => Confirm(AgentConfirmationCategories.MongoDocumentRead, value); }
    public bool ConfirmWorkspaceReads { get => Has(AgentConfirmationCategories.WorkspaceContextRead); set => Confirm(AgentConfirmationCategories.WorkspaceContextRead, value); }
    public bool ConfirmNativeReads { get => Has(AgentConfirmationCategories.NativeFileRead); set => Confirm(AgentConfirmationCategories.NativeFileRead, value); }
    public bool ConfirmEdits { get => Has(AgentConfirmationCategories.EditProposal); set => Confirm(AgentConfirmationCategories.EditProposal, value); }
    public Action<AgentProviderPermissions>? Saved { get; set; }
    /// <summary>Coordinates provider-specific cleanup and durable history deletion as one ordered operation.</summary>
    public Func<string, Task<int>>? EraseHistory { get; set; }

    private bool Has(AgentConfirmationCategories category) => (_permissions.ConfirmationCategories & category) != 0;
    private void Confirm(AgentConfirmationCategories category, bool on) => Change(p => p with { ConfirmationCategories = on ? p.ConfirmationCategories | category : p.ConfirmationCategories & ~category });
    private void Change(Func<AgentProviderPermissions, AgentProviderPermissions> update)
    {
        if (!CanEdit) return;
        _permissions = update(_permissions);
        foreach (var name in new[] { nameof(ActiveFile), nameof(WorkspaceFiles), nameof(ExternalAttachments), nameof(TabMetadata), nameof(InferredSchema), nameof(MongoDocuments), nameof(UseWorkspace), nameof(NativeFileRead), nameof(NativeCommandExecution), nameof(NativeFileWrite), nameof(NativeNetwork), nameof(EditActiveFile), nameof(EditOtherFiles), nameof(KeepHistory), nameof(ConfirmMongoReads), nameof(ConfirmMongoDocumentReads), nameof(ConfirmWorkspaceReads), nameof(ConfirmNativeReads), nameof(ConfirmEdits), nameof(AutomaticActiveFile), nameof(AutomaticTabMetadata), nameof(HasConsent), nameof(ConsentStatusText), nameof(LimitConnections), nameof(DeleteHistoryConfirmation), nameof(CanDeleteHistory), nameof(CanSave) }) OnPropertyChanged(name);
        RefreshToolAvailability();
        NotifyCommandStates();
    }

    private void OnConnectionSelectionChanged(AgentConnectionPermissionItem connection, bool selected)
    {
        if (!CanEdit || !LimitConnections) return;
        var selectedIds = new HashSet<Guid>(_permissions.SelectedConnectionIds ?? []);
        if (selected) selectedIds.Add(connection.Id); else selectedIds.Remove(connection.Id);
        Change(p => p with { SelectedConnectionIds = [.. selectedIds] });
    }

    private void OnReadToolSelectionChanged(AgentProductToolPermissionItem tool, bool selected)
    {
        if (!CanEdit || !ProductToolsAvailable) return;
        var enabled = new HashSet<string>(_permissions.EnabledReadTools ?? [], StringComparer.Ordinal);
        if (selected) enabled.Add(tool.Name); else enabled.Remove(tool.Name);
        Change(p => p with { EnabledReadTools = [.. enabled] });
    }

    private void SyncConnectionSelection()
    {
        var selected = new HashSet<Guid>(_permissions.SelectedConnectionIds ?? []);
        foreach (var item in Connections) item.SetSelected(_permissions.ConnectionScope == AgentConnectionScope.All || selected.Contains(item.Id));
        var enabledTools = new HashSet<string>(_permissions.EnabledReadTools ?? [], StringComparer.Ordinal);
        foreach (var tool in ReadTools) tool.SetSelected(enabledTools.Contains(tool.Name));
        OnPropertyChanged(nameof(LimitConnections));
    }
    private async Task LoadAsync()
    {
        if (_repository is null) { SetLoadFailure(Text.Resolve("agentPermissionsUnavailable")); return; }
        try
        {
            var result = await _repository.LoadAsync(_providerId, CancellationToken.None);
            if (result.Status == AgentPersistenceStatus.Succeeded) { _permissions = result.Value!; _revision = _permissions.Revision; }
            else if (result.Status != AgentPersistenceStatus.NotFound) { SetLoadFailure(Text.Resolve("agentPermissionsLoadFailed")); return; }
            _loadFailed = false;
            _canEdit = true;
            _toolCallLimitText = _permissions.MaximumToolCallsPerTurn?.ToString(CultureInfo.InvariantCulture) ?? string.Empty;
            SyncConnectionSelection();
            RefreshToolAvailability();
            // An in-process provider has no external destination: "no consent, sending blocked" would be false there.
            _localizedStatusKey = !ShowExternalDestinationConsent ? "agentPermissionsLocalReady"
                : _permissions.HasExternalDestinationConsent ? "agentPermissionsConsentActive" : "agentPermissionsNoConsent";
            _status = Text.Resolve(_localizedStatusKey);
            OnPropertyChanged(nameof(CanSave));
            OnPropertyChanged(nameof(CanDeleteHistory));
            OnPropertyChanged(nameof(CanRetryLoad));
            NotifyCommandStates();
            OnPropertyChanged(string.Empty);
        }
        catch { SetLoadFailure(Text.Resolve("agentPermissionsLoadRetry")); }
    }
    private void SetLoadFailure(string message)
    {
        _canEdit = false;
        _loadFailed = true;
        Status = message;
        OnPropertyChanged(nameof(Status));
        OnPropertyChanged(nameof(CanEdit));
        OnPropertyChanged(nameof(CanSave));
        OnPropertyChanged(nameof(CanDeleteHistory));
        OnPropertyChanged(nameof(CanRetryLoad));
        NotifyCommandStates();
    }
    [RelayCommand(CanExecute = nameof(CanRetryLoad))]
    private async Task RetryLoadAsync()
    {
        if (!CanRetryLoad) return;
        IsBusy = true;
        OnPropertyChanged(nameof(IsBusy));
        OnPropertyChanged(nameof(CanRetryLoad));
        RetryLoadCommand.NotifyCanExecuteChanged();
        try { await LoadAsync(); }
        finally
        {
            IsBusy = false;
            OnPropertyChanged(nameof(IsBusy));
            OnPropertyChanged(nameof(CanEdit));
            OnPropertyChanged(nameof(CanSave));
            OnPropertyChanged(nameof(CanDeleteHistory));
            OnPropertyChanged(nameof(CanRetryLoad));
            RetryLoadCommand.NotifyCanExecuteChanged();
            NotifyCommandStates();
        }
    }

    [RelayCommand(CanExecute = nameof(CanDeleteHistory))]
    private void BeginDeleteHistory()
    {
        if (!CanDeleteHistory) return;
        IsConfirmingHistoryDelete = true;
        OnPropertyChanged(nameof(IsConfirmingHistoryDelete));
        ConfirmDeleteHistoryCommand.NotifyCanExecuteChanged();
    }

    [RelayCommand]
    private void CancelDeleteHistory()
    {
        IsConfirmingHistoryDelete = false;
        OnPropertyChanged(nameof(IsConfirmingHistoryDelete));
        ConfirmDeleteHistoryCommand.NotifyCanExecuteChanged();
    }

    private bool CanConfirmDeleteHistory() => CanDeleteHistory && IsConfirmingHistoryDelete;

    private void NotifyCommandStates()
    {
        SaveCommand.NotifyCanExecuteChanged();
        AuthorizeDestinationCommand.NotifyCanExecuteChanged();
        RevokeDestinationCommand.NotifyCanExecuteChanged();
        BeginDeleteHistoryCommand.NotifyCanExecuteChanged();
        ConfirmDeleteHistoryCommand.NotifyCanExecuteChanged();
        RetryLoadCommand.NotifyCanExecuteChanged();
    }

    [RelayCommand(CanExecute = nameof(CanConfirmDeleteHistory))]
    private async Task ConfirmDeleteHistoryAsync()
    {
        if (!CanConfirmDeleteHistory() || _conversations is not { } conversations) return;
        IsBusy = true;
        OnPropertyChanged(nameof(IsBusy));
        OnPropertyChanged(nameof(CanEdit));
        OnPropertyChanged(nameof(CanSave));
        OnPropertyChanged(nameof(CanDeleteHistory));
        ConfirmDeleteHistoryCommand.NotifyCanExecuteChanged();
        try
        {
            Status = Text.Resolve("agentPermissionsDeleting");
            OnPropertyChanged(nameof(Status));
            var erasedCount = 0;
            var eraseHistory = EraseHistory;
            if (eraseHistory is not null)
            {
                erasedCount = await eraseHistory(_providerId);
                Status = Text.Format("agentPermissionsHistoryDeleted", erasedCount);
                IsConfirmingHistoryDelete = false;
                OnPropertyChanged(nameof(IsConfirmingHistoryDelete));
            }
            else
            {
                var result = await conversations.DeleteAllAsync(_providerId, CancellationToken.None);
                if (result.Succeeded)
                {
                    Status = Text.Format("agentPermissionsHistoryDeleted", result.Value);
                    IsConfirmingHistoryDelete = false;
                    OnPropertyChanged(nameof(IsConfirmingHistoryDelete));
                }
                else
                {
                    Status = Text.Resolve("agentPermissionsHistoryDeleteFailed");
                }
            }
        }
        catch { Status = Text.Resolve("agentPermissionsHistoryDeleteFailed"); }
        finally
        {
            IsBusy = false;
            OnPropertyChanged(nameof(Status));
            OnPropertyChanged(nameof(IsBusy));
            OnPropertyChanged(nameof(CanEdit));
            OnPropertyChanged(nameof(CanSave));
            OnPropertyChanged(nameof(CanDeleteHistory));
            ConfirmDeleteHistoryCommand.NotifyCanExecuteChanged();
        }
    }
    [RelayCommand(CanExecute = nameof(CanEdit))]
    private async Task AuthorizeDestinationAsync()
    {
        if (!HasConsent) Change(p => p with { ExternalDestinationConsentAt = DateTimeOffset.UtcNow });
        await SaveAsync();
    }
    [RelayCommand(CanExecute = nameof(CanEdit))]
    private async Task RevokeDestinationAsync() { Change(p => p with { ExternalDestinationConsentAt = null }); await SaveAsync(); }
    [RelayCommand(CanExecute = nameof(CanSave))]
    private async Task SaveAsync()
    {
        if (!CanSave || _repository is not { } repository) return;
        if (!TryParseToolCallLimit(out var limit)) return;
        _permissions = _permissions with { MaximumToolCallsPerTurn = limit };
        IsBusy = true; OnPropertyChanged(nameof(IsBusy)); OnPropertyChanged(nameof(CanEdit)); OnPropertyChanged(nameof(CanSave)); SaveCommand.NotifyCanExecuteChanged();
        try
        {
            var result = await repository.SaveAsync(_permissions, _revision, CancellationToken.None);
            if (result.Succeeded) { _permissions = result.Value!; _revision = _permissions.Revision; Saved?.Invoke(_permissions); Status = Text.Resolve("agentPermissionsSaved"); }
            else
            {
                Status = result.Status == AgentPersistenceStatus.Conflict ? Text.Resolve("agentPermissionsConflict") : Text.Resolve("agentPermissionsSaveFailed");
                if (result.Status == AgentPersistenceStatus.Conflict)
                {
                    _canEdit = false;
                    OnPropertyChanged(nameof(CanEdit));
                }
            }
        }
        catch { Status = Text.Resolve("agentPermissionsSaveFailed"); }
        finally { IsBusy = false; OnPropertyChanged(nameof(IsBusy)); OnPropertyChanged(nameof(Status)); OnPropertyChanged(nameof(CanEdit)); OnPropertyChanged(nameof(CanSave)); OnPropertyChanged(nameof(CanDeleteHistory)); NotifyCommandStates(); }
    }
}
