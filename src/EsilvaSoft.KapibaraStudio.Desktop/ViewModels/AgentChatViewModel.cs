using System.Collections.Concurrent;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;
using System.Globalization;
using System.Collections.ObjectModel;
using System.ComponentModel;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Desktop.Agents;

namespace EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

/// <summary>
/// The single, workspace-global AI Agent panel (ADR-056, P7-CLP-5). It is owned by the <c>WorkspaceViewModel</c> and
/// is not bound to any tab: switching tabs never switches the conversation. Conversations are persisted through
/// <see cref="IAgentConversationRepository"/> (respecting the "Guardar histórico" opt-out, failures visible), permissions
/// through <see cref="IAgentProviderPermissionsRepository"/>. What a turn may do comes only from
/// <see cref="AgentModePolicy"/>; the context travels as chips resolved by <see cref="AgentAttachmentResolver"/>,
/// captured synchronously on the UI thread before any await. A turn belongs to the conversation that started it (own
/// session, own CTS) and its results go only there, even when another conversation is visible. Nothing here branches
/// on a provider brand: providers are described by capabilities (e.g. <see cref="AgentProviderPresentation.SupportsTurnPlan"/>).
/// </summary>
public sealed partial class AgentChatViewModel : ObservableObject, IAsyncDisposable
{
    private readonly AgentChatServices _services;
    private readonly AgentChatTurnSessions _turnSessions;
    private readonly AgentChatTurnEvents _turnEvents;
    private readonly AgentChatTurnPump _turnPump;
    private readonly IAgentChatHost _host;
    private readonly CancellationTokenSource _lifetime = new();
    private readonly Dictionary<Guid, AgentChatConversation> _conversations = [];
    private readonly List<IDisposable> _attachments = [];
    private readonly AgentPanelPreferences? _initialPreferences;
    private readonly Dictionary<string, AgentReasoningPreference> _reasoningPreferences = new(StringComparer.Ordinal);
    private static readonly int[] StandardReasoningBudgets = [128, 256, 512, 1024, 2048, 4096];
    private bool _suppressProviderSwitch;
    private bool _loadingProviderReasoningPreference;
    private bool _disposed;
    private IReadOnlyList<AgentProviderPresentation>? _lastListing;

    /// <param name="services">Chat services; missing pieces make the corresponding feature unavailable.</param>
    /// <param name="host">The workspace: context capture (UI thread), connections, editors and preferences.</param>
    /// <param name="preferences">Panel state restored from the workspace session (provider, model, mode, conversation).</param>
    /// <param name="localSettings">Shared preferences and installed package catalog for the local agent.</param>
    public AgentChatViewModel(AgentChatServices services, IAgentChatHost host, AgentPanelPreferences? preferences = null,
        AutocompleteSettingsViewModel? localSettings = null)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(host);
        _services = services;
        _turnSessions = new(this, services, ReportVolatileProviderSessionId);
        _turnEvents = new(this, services, _turnSessions, property => OnPropertyChanged(property),
            () => PermissionsRequested?.Invoke(this, null), approval => ApprovalRequested?.Invoke(this, approval),
            ObservedToolExecutor, SafeCode, SafeCodeOrNull, ObserveAvailabilityAsync);
        _turnPump = new(services, _turnSessions, _turnEvents, SafeCode, conversation =>
        {
            if (ReferenceEquals(ActiveConversation, conversation)) OnStateChanged(State);
        });
        _localSettings = localSettings is { HasModelCatalog: true } ? localSettings : null;
        WorkspaceFilePicker = new AgentWorkspaceFilePickerViewModel(services.PathProbe, services.FileCatalog);
        _host = host;
        _initialPreferences = preferences;
        if (preferences?.ReasoningByProvider is { } savedReasoning)
            foreach (var preference in savedReasoning) _reasoningPreferences[preference.Key] = preference.Value;
        var localReasoning = preferences?.ReasoningByProvider?.GetValueOrDefault(LocalAgentProvider.Id);
        _reasoningEnabled = localReasoning?.Enabled ?? false;
        _selectedReasoningBudget = localReasoning?.BudgetTokens ?? 512;
        _persistReasoning = localReasoning?.Persist ?? false;
        _reasoningRetentionDays = localReasoning?.RetentionDays ?? 7;
        Modes = AgentModeOption.All();
        _selectedMode = Modes.FirstOrDefault(option => option.Mode == preferences?.SelectedMode) ?? Modes[0];
        _activeConversation = CreateConversation(preferences?.SelectedProviderId ?? "", null);
        Chips.CollectionChanged += (_, _) => ScheduleContextMeasurement();
        LocalizationViewModel.Current.PropertyChanged += OnLocalizationChanged;
        AttachPorts();
        LoadProviders(preferences?.SelectedProviderId, preferences?.SelectedModelId);
        ActiveConversation.ProviderId = SelectedProvider?.ProviderId ?? "";
        ActiveConversation.ModelId = _copilotModelChoiceRequired ? preferences?.SelectedModelId : SelectedModel;
        ActiveConversation.Mode = SelectedMode.Mode;
        WatchConversation(ActiveConversation);
        RefreshAutomaticChips();
        Initialization = InitializeAsync();
    }

    public event EventHandler<AgentApprovalViewModel>? ApprovalRequested;

    public event EventHandler? SettingsRequested;

    /// <summary>The user asked to open the Permissions window (argument: section key or null).</summary>
    public event EventHandler<string?>? PermissionsRequested;

    /// <summary>Asks the view to move focus back to the composer after a user action; streaming never raises it.</summary>
    public event EventHandler? ComposerFocusRequested;

    /// <summary>A confirmation card was added to the visible conversation (the view focuses "Rejeitar").</summary>
    public event EventHandler<AgentToolConfirmationCardItem>? ConfirmationShown;

    /// <summary>"Arquivo externo…": the view opens the native file dialog and calls <see cref="AddExternalFile"/>.</summary>
    public event EventHandler? ExternalFilePickRequested;

    private static LocalizationViewModel Text => LocalizationViewModel.Current;

    /// <summary>Restores permissions, the active conversation and starts the automatic availability check.</summary>
    public Task Initialization { get; }

    public ObservableCollection<AgentProviderOption> Providers { get; } = [];

    public ObservableCollection<string> Models { get; } = [];

    public IReadOnlyList<AgentModeOption> Modes { get; }

    /// <summary>The conversation shown by the panel. Never null (an empty one when nothing was opened).</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Items), nameof(ConversationTitle), nameof(IsEmpty), nameof(ShowEmptyInvitation),
        nameof(ActivePersistenceText), nameof(HasActivePersistenceText), nameof(ActivePersistenceIsError), nameof(ShowStatusLine), nameof(ShowStatusArea))]
    private AgentChatConversation _activeConversation;

    /// <summary>Rows of the visible conversation.</summary>
    public ObservableCollection<AgentChatItemViewModel> Items => ActiveConversation.Items;

    public string ConversationTitle => ActiveConversation.DisplayTitle;

    public bool IsEmpty => ActiveConversation.IsEmpty;

    /// <summary>The empty-conversation invitation is shown only when chatting is actually possible.</summary>
    public bool ShowEmptyInvitation => IsEmpty && IsProviderUsable;

    public bool IsFeatureAvailable => _services.IsComplete;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsExternalDestination), nameof(DestinationText), nameof(DestinationHint),
        nameof(HasModels), nameof(IsStatusError), nameof(ProviderSummary), nameof(ModeText), nameof(HasModeText), nameof(ReadScopeText),
        nameof(HasReadScope), nameof(ReadScopeSummary), nameof(IsReadScopeCritical), nameof(SupportsTurnPlan), nameof(AreChipsEnabled),
        nameof(ShowChipsDisabledNotice), nameof(IsCopilotSubscriptionSelected), nameof(SupportsReasoning), nameof(IsReasoningOptionVisible), nameof(ReasoningBudgets),
        nameof(ReasoningBudgetChoice),
        nameof(IsReasoningAlwaysOn), nameof(CanToggleReasoning), nameof(ReasoningToggleHint))]
    private AgentProviderOption? _selectedProvider;

    [ObservableProperty] private string? _selectedModel;
    private bool _updatingModelCatalog;
    private bool _copilotModelChoiceRequired;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SelectedModeHint))]
    private AgentModeOption _selectedMode;

    public string SelectedModeHint => SelectedMode.Hint;

    [ObservableProperty] private string _composerText = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StatusText), nameof(StatusSummary), nameof(IsStatusError), nameof(IsBusy), nameof(IsIdle),
        nameof(CanToggleReasoning), nameof(CanChangeProvider), nameof(ShowStatusLine), nameof(ShowStatusArea), nameof(ShowEmptyInvitation), nameof(ShowRefreshProviders))]
    private AgentChatState _state;

    /// <summary>Idle notice of the panel (e.g. provider switched); turn details belong to the conversation.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StatusText), nameof(StatusSummary))]
    private string? _statusDetail;

    [ObservableProperty] private bool _isRefreshingProviders;

    public bool HasModels => UsesLocalPicker || Models.Count > 0;

    public bool IsExternalDestination => SelectedProvider?.IsExternal == true;

    public string DestinationText => SelectedProvider?.DestinationText ?? "";

    public string DestinationHint => SelectedProvider?.DestinationHint ?? "";

    /// <summary>Mode chip next to Local/Externo; CLI providers are labeled by their delegated runtime, API providers by billing mode.</summary>
    public string ProviderSummary => SelectedProvider?.ModeText ?? SelectedProvider?.Label ?? Text.Resolve("agentProvider");

    /// <summary>Shows the Copilot-specific data and plan disclosure before each send.</summary>
    public bool IsCopilotSubscriptionSelected => string.Equals(SelectedProvider?.ProviderId,
        AgentProviderIds.GitHubCopilotSubscription, StringComparison.Ordinal);

    public bool ShowStatusLine => State != AgentChatState.Generating ||
        !Items.OfType<AgentChatMessageItem>().Any(static message => message.IsStreaming);

    public bool ShowStatusArea => ShowStatusLine || HasActivePersistenceText || HistoryStatusIsError;

    public string StatusSummary => State == AgentChatState.Ready && string.IsNullOrEmpty(StatusDetail) && !IsCopilotModelSelectionRequired
        ? Text.Resolve("agentReadyCompact") : StatusText;

    public string? ModeText => SelectedProvider?.ModeText;

    public bool HasModeText => ModeText is not null;

    /// <summary>The provider honors plan, system prompt and chips (<see cref="AgentProviderCapabilities.TurnPlan"/>).</summary>
    public bool SupportsTurnPlan => SelectedProvider?.Presentation.SupportsTurnPlan == true;

    public bool SupportsReasoning => SelectedProvider?.Presentation.SupportsReasoning == true;

    public bool IsReasoningOptionVisible => IsFeatureAvailable && SupportsReasoning;

    /// <summary>The selected package always reasons: the choice is shown, checked and locked, with the reason in its tooltip.</summary>
    public bool IsReasoningAlwaysOn => SupportsReasoning && SelectedProvider?.Presentation.ReasoningCanBeDisabled == false;

    public bool CanToggleReasoning => IsIdle && !IsReasoningAlwaysOn;

    /// <summary>Explains a locked toggle; null keeps the control without a tooltip.</summary>
    public string? ReasoningToggleHint => IsReasoningAlwaysOn ? Text.Resolve("agentReasoningAlwaysOn") : null;

    public bool IsReasoningRetentionVisible => IsReasoningOptionVisible &&
        string.Equals(SelectedProvider?.ProviderId, LocalAgentProvider.Id, StringComparison.Ordinal);

    public IReadOnlyList<int> ReasoningRetentionOptions { get; } = [1, 7, 30];

    public IReadOnlyList<int> ReasoningBudgets
    {
        get
        {
            if (SelectedProvider?.Presentation.SupportsReasoning != true) return [];
            var minimum = Math.Clamp(SelectedProvider.Presentation.ReasoningMinimumBudgetTokens ?? 128, 1, 8192);
            var maximum = Math.Clamp(SelectedProvider.Presentation.ReasoningMaximumBudgetTokens ?? 4096, minimum, 8192);
            return StandardReasoningBudgets.Where(value => value >= minimum && value <= maximum)
                .Append(minimum).Append(maximum).Distinct().Order().ToArray();
        }
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsReasoningOptionVisible), nameof(IsReasoningRetentionVisible))]
    private bool _reasoningEnabled;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsReasoningRetentionVisible))]
    private bool _persistReasoning;

    [ObservableProperty]
    private int _reasoningRetentionDays = 7;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ReasoningBudgetChoice))]
    private int _selectedReasoningBudget;

    public int? ReasoningBudgetChoice
    {
        get => SupportsReasoning ? SelectedReasoningBudget : null;
        set
        {
            // The selector clears its value when the provider's choices are replaced.
            if (value is { } budget && ReasoningBudgets.Contains(budget)) SelectedReasoningBudget = budget;
        }
    }

    /// <summary>The visible conversation runs a turn.</summary>
    public bool IsBusy => ActiveConversation.IsBusy;

    public bool IsIdle => !IsBusy;

    public bool CanChangeProvider => IsIdle && IsFeatureAvailable && !_changingPackage;

    /// <summary>Completion of the visible conversation's running turn, for hosts and tests; null when idle.</summary>
    public Task? CurrentTurnCompletion => ActiveConversation.Turn?.Completion;

    public AgentTurnId? ActiveTurnId => ActiveConversation.Turn?.TurnId;

    /// <summary>
    /// Error styling accompanies the text of failure states; a provider whose availability was not checked yet is a
    /// neutral state with its own action, not an error.
    /// </summary>
    public bool IsStatusError => (State == AgentChatState.ProviderUnavailable && SelectedProvider?.IsNotChecked != true) ||
        State is AgentChatState.Unavailable or AgentChatState.NoProvider or AgentChatState.NotAuthenticated or AgentChatState.CredentialExpired or
        AgentChatState.VaultUnavailable or AgentChatState.OutcomeUnknown or AgentChatState.TimedOut or
        AgentChatState.Failed or AgentChatState.ContextFailed or AgentChatState.ReadScopeUnavailable;

    /// <summary>Prefix of localized, provider-reported safe error codes (looked up by code, never by provider).</summary>
    public const string ErrorCodePrefix = "agentError.";

    private bool UsesOfficialCli => SelectedProvider?.UsesOfficialCli == true;

    private string? ActiveDetail => ActiveConversation.TurnState is not null ? ActiveConversation.TurnDetail : StatusDetail;

    public string StatusText
    {
        get
        {
            if (IsIdle && IsCopilotModelSelectionRequired)
                return Text.Resolve("agentCopilotChooseEligibleModel");
            var name = SelectedProvider?.Presentation.DisplayName ?? "";
            var detail = ActiveDetail;
            var text = State switch
            {
                AgentChatState.Unavailable => Text.Resolve("agentStateUnavailable"),
                AgentChatState.NoProvider => Text.Resolve("agentStateNoProvider"),
                AgentChatState.ProviderUnavailable => Text.Format("agentStateProviderUnavailable", name,
                    SelectedProvider?.UnavailableText ?? Text.Resolve("agentSettingsUnavailable")),
                AgentChatState.NotAuthenticated => Text.Format(UsesOfficialCli ? "agentStateCliSignedOut" : "agentStateNotAuthenticated", name),
                AgentChatState.CredentialExpired => UsesOfficialCli
                    ? Text.Format("agentStateCliBlocked", name, SelectedProvider?.UnavailableText ?? "")
                    : Text.Format("agentStateCredentialExpired", name),
                AgentChatState.VaultUnavailable => Text.Format("agentStateVaultUnavailable", name),
                AgentChatState.Ready => Text.Resolve("agentStateReady"),
                AgentChatState.ReadScopeUnavailable => Text.Format("agentStateReadScopeUnavailable", name),
                AgentChatState.Connecting => Text.Format("agentStateConnecting", name),
                AgentChatState.Generating => Text.Resolve("agentStateGenerating"),
                AgentChatState.WaitingTool => Text.Resolve("agentStateWaitingTool"),
                AgentChatState.WaitingApproval => Text.Resolve("agentStateWaitingApproval"),
                AgentChatState.Cancelling => Text.Resolve("agentStateCancelling"),
                AgentChatState.Completed => Text.Resolve("agentStateCompleted"),
                AgentChatState.Cancelled => Text.Resolve("agentStateCancelled"),
                AgentChatState.OutcomeUnknown => Described(detail) is { } uncertain
                    ? Text.Format("agentStateOutcomeUnknownDescribed", uncertain)
                    : Text.Resolve("agentStateOutcomeUnknown"),
                AgentChatState.TimedOut => Text.Resolve("agentStateTimedOut"),
                AgentChatState.ContextFailed => Text.Resolve("agentStateAttachmentsRefused"),
                _ => detail is { } code && Text.HasTranslation(ErrorCodePrefix + code)
                    ? Text.Format("agentStateFailedDescribed", Text.Resolve(ErrorCodePrefix + code), code)
                    : Text.Format("agentStateFailed", detail ?? "AgentFailure"),
            };
            return State is AgentChatState.Ready && StatusDetail is { Length: > 0 } notice ? notice : text;
        }
    }

    private static string? Described(string? code) =>
        code is { Length: > 0 } && Text.HasTranslation(ErrorCodePrefix + code) ? Text.Resolve(ErrorCodePrefix + code) : null;

    // ---- Read scope of CLI-delegated providers (the folder their native reads use in a new session). ----

    private (string ProviderId, string? Candidate, AgentCliReadScope Scope, AgentCliProviderProfile Profile)? _readScopeCache;

    /// <summary>
    /// Permanent read notice of a CLI-delegated provider: the folder its native read tools may read in a new session
    /// (or none) and that what is read goes to the recipient. Empty otherwise.
    /// </summary>
    public string ReadScopeText
    {
        get
        {
            if (IsCopilotSubscriptionSelected)
            {
                // Copilot exposes product tools only. Its account handler has no native CLI read scope;
                // that absence says nothing about the folder captured for the product tools in the next turn.
                var candidate = SessionFolderCandidate();
                var description = candidate is null ? Text.Resolve("agentCopilotNoWorkspaceScope")
                    : Text.Format("agentCopilotWorkspaceScope", candidate);
                return description;
            }
            if (CurrentReadScope() is not { } current)
            {
                return "";
            }

            var (scope, profile) = current;
            var text = AgentCliReadScopeText.Describe(scope, profile);
            if (scope.BlocksSending)
            {
                return text;
            }

            var conversation = ActiveConversation;
            var pinned = conversation.HasSessionWorkingDirectory && conversation.SessionProviderId == SelectedProvider!.ProviderId &&
                !string.Equals(conversation.SessionWorkingDirectory, scope.CandidateDirectory, StringComparison.Ordinal)
                    ? " " + Text.Format("agentCliReadScopeSessionPinned", conversation.SessionWorkingDirectory ?? Text.Resolve("agentCliReadScopeNoFolder"))
                    : "";
            return text + " " + Text.Resolve("agentCliReadScopeNewSessions") + pinned;
        }
    }

    public bool HasReadScope => ReadScopeText.Length > 0;

    public string ReadScopeSummary => Text.Resolve((IsCopilotSubscriptionSelected
        ? SessionFolderCandidate() : CurrentReadScope()?.Scope.CandidateDirectory) is null
        ? "agentReadScopeNoWorkspaceSummary" : "agentReadScopeDetails");

    // Keep blocked or pinned-session scope warnings expanded; routine scope details can be disclosed on demand.
    public bool IsReadScopeCritical => !IsCopilotSubscriptionSelected && (IsReadScopeBlocked ||
        (CurrentReadScope()?.Scope.Rejection is not null and not AgentCliReadScopeRejection.None and not AgentCliReadScopeRejection.NotProvided) ||
        (CurrentReadScope() is { } current && ActiveConversation.HasSessionWorkingDirectory &&
         ActiveConversation.SessionProviderId == SelectedProvider?.ProviderId &&
         !string.Equals(ActiveConversation.SessionWorkingDirectory, current.Scope.CandidateDirectory, StringComparison.Ordinal)));

    /// <summary>Neither the chosen folder nor the dedicated folder can be used: no session can start (no fallback).</summary>
    public bool IsReadScopeBlocked => CurrentReadScope()?.Scope.BlocksSending == true;

    /// <summary>Folder captured when the visible conversation's session started.</summary>
    public string? SessionWorkingDirectory => ActiveConversation.SessionWorkingDirectory;

    public bool HasSessionWorkingDirectory => ActiveConversation.HasSessionWorkingDirectory;

    private (AgentCliReadScope Scope, AgentCliProviderProfile Profile)? CurrentReadScope()
    {
        if (SelectedProvider is not { UsesOfficialCli: true } provider || _services.CliAccountPresentation is not { } presentation)
        {
            return null;
        }

        var candidate = SessionFolderCandidate();
        if (_readScopeCache is { } cached && cached.ProviderId == provider.ProviderId && cached.Candidate == candidate)
        {
            return (cached.Scope, cached.Profile);
        }

        try
        {
            if (presentation.Describe(provider.ProviderId) is not { } profile)
            {
                return null;
            }

            var scope = presentation.DescribeReadScope(provider.ProviderId, candidate);
            _readScopeCache = (provider.ProviderId, candidate, scope, profile);
            return (scope, profile);
        }
        catch (Exception)
        {
            return null;
        }
    }

    /// <summary>The Files panel folder a new session would receive (none when the permissions disable it).</summary>
    private string? SessionFolderCandidate()
    {
        string? folder;
        try
        {
            folder = _host.WorkspaceFolder;
        }
        catch (Exception)
        {
            folder = null;
        }

        if (string.IsNullOrWhiteSpace(folder))
        {
            return null;
        }

        return CurrentPermissions is { IsWellFormed: true, Workspace.UseFilesFolder: false } ? null : folder;
    }

    /// <summary>Called when the Files panel folder changes: the notice always shows the folder a new session would use.</summary>
    public void RefreshReadScope()
    {
        _readScopeCache = null;
        OnPropertyChanged(nameof(ReadScopeText));
        OnPropertyChanged(nameof(HasReadScope));
        OnPropertyChanged(nameof(ReadScopeSummary));
        OnPropertyChanged(nameof(IsReadScopeCritical));
        OnPropertyChanged(nameof(IsReadScopeBlocked));
        RefreshSendBlock();
        if (IsIdle)
        {
            UpdateIdleState();
        }

        NotifyCommands();
    }

    /// <summary>
    /// Executor named on native-tool cards: the official CLI profile of the turn's provider when the host describes one,
    /// otherwise its display name. Looked up by provider ID through the port, never by brand.
    /// </summary>
    private string? ObservedToolExecutor(string providerId)
    {
        try
        {
            return _services.CliAccountPresentation?.Describe(providerId)?.CliName ??
                Providers.FirstOrDefault(p => p.ProviderId == providerId)?.Presentation.DisplayName;
        }
        catch (Exception)
        {
            return null;
        }
    }

    // ---- Providers, models and modes. ----

    /// <summary>Re-reads provider availability, e.g. after the settings window closed. Keeps the conversation.</summary>
    public void ReloadProviders() => LoadProviders(SelectedProvider?.ProviderId, SelectedModel);

    /// <summary>Re-reads the catalog only when its cached listing changed since the last load.</summary>
    public void ReloadProvidersIfChanged()
    {
        if (!_services.IsComplete)
        {
            return;
        }

        IReadOnlyList<AgentProviderPresentation> current;
        try
        {
            current = _services.Catalog!.List();
        }
        catch (Exception)
        {
            return;
        }

        if (!ReferenceEquals(current, _lastListing))
        {
            ReloadProviders();
        }
    }

    public AgentSettingsViewModel CreateSettingsViewModel() =>
        new(_services.Catalog, _services.Credentials, SelectedProvider?.ProviderId, _services.AccountManager,
            _services.CliAccountPresentation, _services.Availability, () => _host.WorkspaceFolder,
            _services.CopilotCliConfiguration, _host.SaveCopilotCliExecutablePathAsync);

    private void LoadProviders(string? keepProviderId, string? keepModel)
    {
        var previous = SelectedProvider;
        _suppressProviderSwitch = true;
        try
        {
            Providers.Clear();
            IReadOnlyList<AgentProviderPresentation> listed = [];
            if (_services.IsComplete)
            {
                try
                {
                    listed = _services.Catalog!.List();
                    _lastListing = listed;
                }
                catch (Exception)
                {
                    listed = [];
                }
            }

            foreach (var item in listed.Where(static item => !string.IsNullOrWhiteSpace(item.ProviderId)))
            {
                Providers.Add(new AgentProviderOption(item));
            }

            // Only an explicit previous choice is kept; otherwise the first *available* provider is preselected so the
            // destination is visible. Preselection never grants consent to send.
            var match = keepProviderId is null ? null : Providers.FirstOrDefault(p => p.ProviderId == keepProviderId);
            SelectedProvider = match ?? Providers.FirstOrDefault(static p => p.Presentation.IsAvailable) ?? Providers.FirstOrDefault();
            LoadModels(keepModel);
        }
        finally
        {
            _suppressProviderSwitch = false;
        }

        if (previous is not null && SelectedProvider is not null && previous.ProviderId != SelectedProvider.ProviderId)
        {
            OnProviderSwitched(previous);
        }

        RefreshSendBlock();
        RefreshAutomaticChips();
        UpdateIdleState();
        OnPropertyChanged(nameof(AvailabilityText));
            OnPropertyChanged(nameof(StatusSummary));
    }

    private void LoadModels(string? keep)
    {
        // A previous unresolved choice belongs to the conversation, even though the selector is empty.
        if (keep is null && _copilotModelChoiceRequired && IsCopilotSubscriptionSelected &&
            ActiveConversation.ProviderId == SelectedProvider?.ProviderId)
            keep = ActiveConversation.ModelId;
        _updatingModelCatalog = true;
        try
        {
            _copilotModelChoiceRequired = false;
            Models.Clear();
            foreach (var model in SelectedProvider?.Presentation.Models ?? [])
            {
                Models.Add(model);
            }

            // A restored conversation may target a saved CLI model while its first account/model discovery is still
            // running. Keep that selection visible until the active check completes; then this method runs again against
            // the published list. Copilot requires an explicit choice if the model is no longer eligible.
            var selectedProviderId = SelectedProvider?.ProviderId;
            var accountProvider = SelectedProvider?.Presentation.AuthenticationMethods.Any(static method =>
                method is AgentAuthenticationMethod.OfficialCliDelegated or AgentAuthenticationMethod.OfficialAppServerDelegated) == true;
            var availability = selectedProviderId is null ? null : _services.Availability?.Current(selectedProviderId);
            var accountCheckPending = accountProvider && SelectedProvider?.Presentation.IsAvailable != true &&
                _services.Availability is not null &&
                (availability is null or { State: AgentProviderAvailabilityState.Checking or AgentProviderAvailabilityState.NotChecked });
            if (accountCheckPending && keep is { Length: > 0 } && !Models.Contains(keep))
            {
                Models.Insert(0, keep);
                SelectedModel = keep;
                OnPropertyChanged(nameof(HasModels));
                return;
            }

            if (IsCopilotSubscriptionSelected && keep is not null && !Models.Contains(keep))
            {
                _copilotModelChoiceRequired = true;
                SelectedModel = null;
                OnPropertyChanged(nameof(HasModels));
                return;
            }
            var fallback = CurrentPermissions?.DefaultModel;
            SelectedModel = keep is not null && Models.Contains(keep) ? keep
                : fallback is not null && Models.Contains(fallback) ? fallback
                : Models.FirstOrDefault();
            OnPropertyChanged(nameof(HasModels));
        }
        finally
        {
            _updatingModelCatalog = false;
            NotifyModelChoices();
            OnPropertyChanged(nameof(StatusText));
            OnPropertyChanged(nameof(StatusSummary));
            SendCommand.NotifyCanExecuteChanged();
        }
    }

    partial void OnSelectedProviderChanged(AgentProviderOption? oldValue, AgentProviderOption? newValue)
    {
        // Vale também na carga inicial e na atualização do catálogo, quando a troca de provider é suprimida: um pacote que
        // sempre raciocina não pode ficar com a opção desmarcada por uma preferência salva com outro pacote.
        if (IsReasoningAlwaysOn && !ReasoningEnabled)
        {
            _loadingProviderReasoningPreference = true;
            try { ReasoningEnabled = true; }
            finally { _loadingProviderReasoningPreference = false; }
        }
        if (_suppressProviderSwitch)
        {
            return;
        }

        if (UsesLocalPicker) _catalogReady = false;
        LoadModels(null);
        OnProviderSwitched(oldValue);
        if (UsesLocalPicker) _ = RefreshLocalModelsAsync();
        RefreshSendBlock();
        RefreshAutomaticChips();
        UpdateIdleState();
    }

    /// <summary>
    /// A different provider is a different recipient: the conversation is not transferred. An empty idle conversation
    /// simply changes provider; otherwise a new conversation starts (the previous one stays in the history).
    /// </summary>
    private void OnProviderSwitched(AgentProviderOption? previous)
    {
        _readScopeCache = null;
        var provider = SelectedProvider;
        if (provider is null)
        {
            return;
        }
        RestoreReasoning(provider);

        _ = EnsurePermissionsAsync(provider.ProviderId);
        var conversation = ActiveConversation;
        if (conversation.ProviderId == provider.ProviderId)
        {
            return;
        }

        if (conversation.IsEmpty && !conversation.IsBusy)
        {
            conversation.ProviderId = provider.ProviderId;
            conversation.ModelId = SelectedModel;
            _ = CloseSessionAsync(conversation);
        }
        else
        {
            ActivateConversation(CreateConversation(provider.ProviderId, SelectedModel));
        }

        if (previous is not null)
        {
            StatusDetail = Text.Format("agentProviderSwitched", provider.Presentation.DisplayName);
        }

        StartAutomaticAvailabilityCheck();
        _host.OnPanelPreferencesChanged();
        OnPropertyChanged(nameof(UsageDetails));
    }

    private void RestoreReasoning(AgentProviderOption provider)
    {
        var reasoning = _reasoningPreferences.GetValueOrDefault(provider.ProviderId);
        _loadingProviderReasoningPreference = true;
        try
        {
            // Uma preferência salva com outro pacote não desliga o raciocínio de um pacote que sempre pensa.
            ReasoningEnabled = IsReasoningAlwaysOn || (reasoning?.Enabled ?? provider.Presentation.ReasoningDefaultEnabled);
            var budgetOptions = ReasoningBudgets;
            var preferredBudget = reasoning?.BudgetTokens ?? provider.Presentation.ReasoningDefaultBudgetTokens ?? 512;
            SelectedReasoningBudget = budgetOptions.Count == 0 ? 512 : budgetOptions.OrderBy(value => Math.Abs(value - preferredBudget)).First();
            PersistReasoning = reasoning?.Persist ?? false;
            ReasoningRetentionDays = reasoning?.RetentionDays ?? 7;
        }
        finally
        {
            _loadingProviderReasoningPreference = false;
        }
        OnPropertyChanged(nameof(ReasoningEnabled));
        OnPropertyChanged(nameof(SelectedReasoningBudget));
        OnPropertyChanged(nameof(IsReasoningOptionVisible));
        OnPropertyChanged(nameof(IsReasoningRetentionVisible));
    }

    partial void OnSelectedModelChanged(string? value)
    {
        OnPropertyChanged(nameof(ModelChoice));
        OnPropertyChanged(nameof(ModelCaption));
        OnPropertyChanged(nameof(ModelHint));
        ScheduleContextMeasurement();
        if (!_updatingModelCatalog && IsCopilotSubscriptionSelected && value is not null && Models.Contains(value))
            _copilotModelChoiceRequired = false;
        if ((!_updatingModelCatalog || !IsCopilotSubscriptionSelected) && !ActiveConversation.IsBusy)
        {
            ActiveConversation.ModelId = value;
        }

        OnPropertyChanged(nameof(StatusText));
        OnPropertyChanged(nameof(StatusSummary));
        SendCommand.NotifyCanExecuteChanged();
        if (!_updatingModelCatalog && !_suppressProviderSwitch)
        {
            _host.OnPanelPreferencesChanged();
        }
    }

    partial void OnSelectedModeChanged(AgentModeOption value)
    {
        ScheduleContextMeasurement();
        if (!ActiveConversation.IsBusy)
        {
            ActiveConversation.Mode = value.Mode;
        }

        RefreshSendBlock();
        _host.OnPanelPreferencesChanged();
    }

    partial void OnReasoningEnabledChanged(bool value)
    {
        SaveReasoningPreference();
    }

    partial void OnSelectedReasoningBudgetChanged(int value)
    {
        SaveReasoningPreference();
    }

    private void SaveReasoningPreference()
    {
        if (!_loadingProviderReasoningPreference && SelectedProvider is { } provider && ReasoningBudgets.Contains(SelectedReasoningBudget))
        {
        _reasoningPreferences[provider.ProviderId] = new AgentReasoningPreference(ReasoningEnabled, SelectedReasoningBudget,
            PersistReasoning, ReasoningRetentionDays);
            _host.OnPanelPreferencesChanged();
        }
    }

    partial void OnPersistReasoningChanged(bool value)
    {
        if (_loadingProviderReasoningPreference) return;
        SaveReasoningPreference();
        if (string.Equals(SelectedProvider?.ProviderId, LocalAgentProvider.Id, StringComparison.Ordinal))
        {
            if (!value)
            {
                foreach (var conversation in _conversations.Values.Where(item =>
                             string.Equals(item.ProviderId, LocalAgentProvider.Id, StringComparison.Ordinal)))
                {
                    conversation.AllowReasoningPersistence = false;
                    if (conversation.Turn is { } turn) turn.PersistReasoning = false;
                    foreach (var reasoning in conversation.Items.OfType<AgentReasoningItem>())
                        reasoning.IsRetentionEligible = false;
                }
            }
            _ = CleanupExpiredReasoningAsync();
        }
    }

    partial void OnReasoningRetentionDaysChanged(int value)
    {
        SaveReasoningPreference();
        if (!_loadingProviderReasoningPreference && PersistReasoning &&
            string.Equals(SelectedProvider?.ProviderId, LocalAgentProvider.Id, StringComparison.Ordinal))
        {
            foreach (var conversation in _conversations.Values.Where(item =>
                         string.Equals(item.ProviderId, LocalAgentProvider.Id, StringComparison.Ordinal)))
            {
                if (conversation.Turn is { } turn) turn.ReasoningRetentionDays = value;
                foreach (var reasoning in conversation.Items.OfType<AgentReasoningItem>())
                {
                    if (reasoning.RetentionExpiresAtUtc is { } expiry && expiry > MaximumReasoningExpiry(reasoning.Timestamp, value))
                        reasoning.RetentionExpiresAtUtc = MaximumReasoningExpiry(reasoning.Timestamp, value);
                }
            }
            _ = CleanupExpiredReasoningAsync();
        }
    }

    private static DateTimeOffset MaximumReasoningExpiry(DateTimeOffset timestamp, int days)
    {
        try { return timestamp.ToUniversalTime().AddDays(days); }
        catch (ArgumentOutOfRangeException) { return DateTimeOffset.MaxValue; }
    }

    partial void OnComposerTextChanged(string value)
    {
        ScheduleContextMeasurement();
        // Typing again clears the terminal state of the previous turn (the rows stay).
        if (ActiveConversation is { IsBusy: false, TurnState: { } terminal } conversation && terminal is not AgentChatState.Connecting)
        {
            conversation.TurnState = null;
            conversation.TurnDetail = null;
            UpdateIdleState();
        }

        NotifyCommands();
    }

    partial void OnStateChanged(AgentChatState value) => NotifyCommands();

    partial void OnActiveConversationChanged(AgentChatConversation? oldValue, AgentChatConversation newValue)
    {
        ScheduleContextMeasurement();
        _readScopeCache = null;
        OnPropertyChanged(nameof(IsBusy));
        OnPropertyChanged(nameof(IsIdle));
        OnPropertyChanged(nameof(CanToggleReasoning));
        OnPropertyChanged(nameof(CanChangeProvider));
        OnPropertyChanged(nameof(ReadScopeText));
        OnPropertyChanged(nameof(HasReadScope));
        OnPropertyChanged(nameof(ReadScopeSummary));
        OnPropertyChanged(nameof(IsReadScopeCritical));
        OnPropertyChanged(nameof(UsageDetails));
        UpdateIdleState();
        NotifyCommands();
        RefreshHistoryActiveFlags();
    }

    private void NotifyCommands()
    {
        OnPropertyChanged(nameof(CanChangeModel));
        SendCommand.NotifyCanExecuteChanged();
        CancelTurnCommand.NotifyCanExecuteChanged();
        ConfigureCommand.NotifyCanExecuteChanged();
        RefreshProvidersCommand.NotifyCanExecuteChanged();
        RetryAvailabilityCommand.NotifyCanExecuteChanged();
        NewConversationCommand.NotifyCanExecuteChanged();
        AttachWorkspaceFileCommand.NotifyCanExecuteChanged();
        AttachExternalFileCommand.NotifyCanExecuteChanged();
        OnPropertyChanged(nameof(ShowRefreshProviders));
        OnPropertyChanged(nameof(ShowEmptyInvitation));
    }

    /// <summary>Shows the visible conversation's turn state, or the provider readiness when it is idle.</summary>
    private void UpdateIdleState()
    {
        OnPropertyChanged(nameof(IsBusy));
        OnPropertyChanged(nameof(IsIdle));
        OnPropertyChanged(nameof(CanToggleReasoning));
        OnPropertyChanged(nameof(CanChangeProvider));
        // Provider availability/auth refresh may finish while a turn is already connecting or streaming. Restore the
        // active conversation's own state when switching back to it; the turn completion calls this method again
        // after clearing its run handle.
        if (ActiveConversation.Turn is not null)
        {
            State = ActiveConversation.TurnState ?? AgentChatState.Connecting;
            OnPropertyChanged(nameof(StatusText));
            OnPropertyChanged(nameof(IsStatusError));
            return;
        }

        if (ActiveConversation.TurnState is { } turnState)
        {
            State = turnState;
            OnPropertyChanged(nameof(StatusText));
            OnPropertyChanged(nameof(IsStatusError));
            return;
        }

        // A credential problem is reported before generic unavailability because it has a concrete action.
        State = !IsFeatureAvailable ? AgentChatState.Unavailable
            : SelectedProvider is not { } provider ? AgentChatState.NoProvider
            : provider.Presentation.AuthState switch
            {
                AgentProviderAuthState.NotConfigured => AgentChatState.NotAuthenticated,
                AgentProviderAuthState.Invalid or AgentProviderAuthState.Expired => AgentChatState.CredentialExpired,
                AgentProviderAuthState.VaultUnavailable => AgentChatState.VaultUnavailable,
                _ when !provider.Presentation.IsAvailable => AgentChatState.ProviderUnavailable,
                _ when IsReadScopeBlocked => AgentChatState.ReadScopeUnavailable,
                _ => AgentChatState.Ready,
            };
        OnPropertyChanged(nameof(StatusText));
        OnPropertyChanged(nameof(IsStatusError));
        OnPropertyChanged(nameof(ShowRefreshProviders));
    }

    private bool IsProviderUsable =>
        IsFeatureAvailable && SelectedProvider is { Presentation: { IsAvailable: true } presentation } &&
        presentation.AuthState is AgentProviderAuthState.NotRequired or AgentProviderAuthState.Configured && !IsReadScopeBlocked;

    private bool HasEligibleCopilotModel => !IsCopilotSubscriptionSelected ||
        SelectedModel is { Length: > 0 } model && Models.Contains(model);

    private bool IsCopilotModelSelectionRequired => IsCopilotSubscriptionSelected && IsProviderUsable &&
        (_copilotModelChoiceRequired || !HasEligibleCopilotModel);

    /// <summary>"Check availability" is offered only while no usable provider is selected and nothing runs.</summary>
    public bool ShowRefreshProviders => IsFeatureAvailable && IsIdle && !IsProviderUsable && State != AgentChatState.ReadScopeUnavailable &&
        !ShowAvailabilityRetry;

    private bool CanRefreshProviders() => IsFeatureAvailable && IsIdle && !IsRefreshingProviders;

    /// <summary>
    /// Explicit user action: re-checks local configuration and vault presence of every provider (never network or
    /// authentication).
    /// </summary>
    [RelayCommand(CanExecute = nameof(CanRefreshProviders))]
    private async Task RefreshProvidersAsync()
    {
        IsRefreshingProviders = true;
        StatusDetail = null;
        var failed = false;
        try
        {
            await _services.Catalog!.RefreshAsync(_lifetime.Token);
        }
        catch (OperationCanceledException) when (_lifetime.IsCancellationRequested)
        {
            return;
        }
        catch (Exception)
        {
            failed = true;
        }
        finally
        {
            IsRefreshingProviders = false;
        }

        ReloadProviders();
        if (!failed && UsesLocalPicker) await RefreshLocalModelsAsync();
        if (failed)
        {
            StatusDetail = Text.Resolve("agentRefreshFailed");
        }
    }

    partial void OnIsRefreshingProvidersChanged(bool value) => RefreshProvidersCommand.NotifyCanExecuteChanged();

    private bool CanConfigure() => IsFeatureAvailable;

    [RelayCommand(CanExecute = nameof(CanConfigure))]
    private void Configure() => SettingsRequested?.Invoke(this, EventArgs.Empty);

    private void OnLocalizationChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(LocalizationViewModel.Language))
        {
            return;
        }

        void RefreshLocalizedState()
        {
            if (_disposed) return;
            RebuildLocalChoices();
            foreach (var mode in Modes) mode.RefreshLocalizedText();
            foreach (var conversation in _conversations.Values)
                foreach (var tool in conversation.Items.OfType<AgentToolCallItem>()) tool.RefreshLocalizedText();
            OnPropertyChanged(nameof(SelectedModeHint));
            NotifyMetricProperties();
            OnPropertyChanged(nameof(StatusText));
            OnPropertyChanged(nameof(DestinationText));
            OnPropertyChanged(nameof(DestinationHint));
            OnPropertyChanged(nameof(ModeText));
            OnPropertyChanged(nameof(ProviderSummary));
            OnPropertyChanged(nameof(PermissionsSummary));
            OnPropertyChanged(nameof(ContextSummary));
            OnPropertyChanged(nameof(AvailabilityText));
            OnPropertyChanged(nameof(StatusSummary));
            OnPropertyChanged(nameof(SendBlockText));
            OnPropertyChanged(nameof(ConversationTitle));
            RefreshReadScope();
        }

        if (Dispatcher.UIThread.CheckAccess()) RefreshLocalizedState();
        else Dispatcher.UIThread.Post(RefreshLocalizedState);
    }

    private Task CloseSessionAsync(AgentChatConversation conversation) => _turnSessions.CloseSessionAsync(conversation);

    private bool CanSend() => !string.IsNullOrWhiteSpace(ComposerText) && IsIdle && IsProviderUsable && IsLocalChoiceReady && HasEligibleCopilotModel &&
        SelectedProvider is { } provider &&
        (CurrentPermissions is { IsWellFormed: true } || !provider.IsExternal) && SendBlock == AgentSendBlock.None;

    /// <summary>Direct send. Message, provider, mode, permissions, chips and active tab are snapshotted before awaiting.</summary>
    [RelayCommand(CanExecute = nameof(CanSend))]
    private async Task SendAsync()
    {
        if (!CanSend() || SelectedProvider is not { } provider)
            return;
        var permissions = CurrentPermissions ?? (provider.IsExternal ? null : AgentProviderPermissions.Default(provider.ProviderId));
        if (permissions is not { IsWellFormed: true }) return;
        // Records retain collection references. Freeze them before attachment reads await so the request and
        // its tool plan use the same permissions, even when the original settings lists change during preparation.
        permissions = permissions with
        {
            Workspace = permissions.Workspace with { Exclusions = Array.AsReadOnly(permissions.Workspace.EffectiveExclusions.ToArray()) },
            EnabledReadTools = permissions.EnabledReadTools is { } tools ? Array.AsReadOnly(tools.ToArray()) : null!,
            SelectedConnectionIds = permissions.SelectedConnectionIds is { } ids ? Array.AsReadOnly(ids.ToArray()) : null!,
        };
        var message = ComposerText.Trim();
        var mode = SelectedMode.Mode;
        var modelId = SelectedModel;
        var reasoning = provider.Presentation.SupportsReasoning
            ? new AgentReasoningOptions(ReasoningEnabled || IsReasoningAlwaysOn, SelectedReasoningBudget)
            : null;
        var conversation = ActiveConversation;
        var context = _host.CaptureWorkspace();
        if (!permissions.Workspace.UseFilesFolder)
            context = context with { WorkspaceFolder = null };
        var capturedChips = Chips.ToArray();
        var requests = capturedChips.Select(static chip => chip.ToRequest()).ToArray();
        var workingDirectory = context.WorkspaceFolder;
        var turnId = AgentTurnId.New();
        var facts = CapturePlatformFacts(workingDirectory);
        var plan = AgentModePolicy.Plan(mode, permissions, facts, requireExternalDestinationConsent: provider.IsExternal);
        if (plan.IsBlocked)
        {
            RefreshSendBlock();
            return;
        }

        var run = new AgentChatTurnRun(turnId, CancellationTokenSource.CreateLinkedTokenSource(_lifetime.Token))
        {
            ProviderId = provider.ProviderId,
            LocalQuestion = UsesLocalPicker ? message : null,
            LocalPackage = UsesLocalPicker ? _localSettings!.SavedSettings.ChatModel : null,
            PersistProviderSession = permissions.KeepHistory,
            PersistReasoning = string.Equals(provider.ProviderId, LocalAgentProvider.Id, StringComparison.Ordinal) &&
                PersistReasoning && permissions.KeepHistory,
            ReasoningRetentionDays = ReasoningRetentionDays,
            HasCapturedDocumentTool = conversation.HasCapturedDocumentTool,
            Conversation = conversation,
        };
        conversation.Turn = run;
        conversation.TurnState = AgentChatState.Connecting;
        conversation.TurnDetail = null;
        conversation.ProviderId = provider.ProviderId;
        conversation.ModelId = modelId;
        conversation.Mode = mode;
        conversation.UsageTurns[turnId] = new AgentUsageAccumulator();
        ComposerText = "";
        StatusDetail = null;
        State = AgentChatState.Connecting;
        ComposerFocusRequested?.Invoke(this, EventArgs.Empty);
        run.Completion = RunPreparedTurnAsync(run, provider.ProviderId, modelId, workingDirectory,
            message, mode, permissions, plan, context, requests, capturedChips, reasoning, provider.IsExternal);
        await run.Completion;
    }

    private async Task RunPreparedTurnAsync(AgentChatTurnRun run, string providerId, string? modelId, string? workingDirectory,
        string message, AgentOperationMode mode, AgentProviderPermissions permissions, AgentTurnPlan plan,
        AgentWorkspaceContext context, IReadOnlyList<AgentAttachmentRequest> requests,
        AgentContextChipViewModel[] capturedChips, AgentReasoningOptions? reasoning, bool requireExternalDestinationConsent)
    {
        try
        {
            var resolution = await AgentAttachmentResolver.ResolveAsync(requests, context, permissions, message, run.Cancellation.Token, _services.FileReader, _services.PathProbe,
                requireExternalDestinationConsent);
            if (!resolution.Succeeded)
            {
                // A background preparation owns its captured chips, never the current composer's indexes.
                if (ReferenceEquals(ActiveConversation, run.Conversation))
                    foreach (var failure in resolution.Failures)
                        if (failure.RequestIndex < capturedChips.Length && Chips.Contains(capturedChips[failure.RequestIndex]))
                            capturedChips[failure.RequestIndex].Error = failure.Error;
                run.ErrorCode = "AttachmentsRefused";
                _turnEvents.Finish(run, AgentTurnOutcome.Failed);
                return;
            }
            foreach (var chip in capturedChips.Where(static chip => !chip.IsAutomatic)) Chips.Remove(chip);
            OnPropertyChanged(nameof(HasChips));
            OnPropertyChanged(nameof(ContextSummary));
            var systemPrompt = AgentSystemPromptBuilder.Build(new AgentSystemPromptContext(plan,
                context.WorkspaceFolder, permissions.DataSending.ActiveFile ? context.ActiveFileName : null));
            var request = new AgentTurnRequest(run.TurnId, message, context.TabId ?? "", context.DocumentVersion ?? 0)
            {
                Plan = plan, SystemPrompt = systemPrompt, Attachments = resolution.Attachments,
                ConversationId = run.Conversation.Id, Permissions = permissions, WorkspaceContext = context,
                Reasoning = reasoning,
            };
            run.Conversation.Items.Add(new AgentChatMessageItem(AgentChatRole.User, message,
                attachments: resolution.Attachments.Select(static attachment => attachment.ToDescriptor()).ToArray())
            {
                ContextMeasurement = AgentContextMeasurement.Capture(request),
            });
            var newCopilotReservation = false;
            if (permissions.KeepHistory &&
                string.Equals(providerId, AgentProviderIds.GitHubCopilotSubscription, StringComparison.Ordinal))
            {
                newCopilotReservation = run.Conversation.ProviderSessionId is null;
                if (!await ReserveCopilotSessionAsync(run.Conversation, run.Cancellation.Token))
                {
                    run.ErrorCode = "CopilotHistoryReservationFailed";
                    _turnEvents.Finish(run, AgentTurnOutcome.Failed);
                    return;
                }
            }
            else if (permissions.KeepHistory && string.Equals(providerId, LocalAgentProvider.Id, StringComparison.Ordinal))
            {
                // Persist the captured user message and pending marker before starting local inference. A normal
                // terminal save clears the marker; after an interruption it reopens as a notice without replay.
                await SaveConversationAsync(run.Conversation);
                run.Cancellation.Token.ThrowIfCancellationRequested();
            }

            await _turnPump.RunTurnAsync(run, providerId, modelId, workingDirectory, request, newCopilotReservation);
        }
        catch (OperationCanceledException) when (run.Cancellation.IsCancellationRequested)
        {
            if (run.Conversation.Turn == run) _turnEvents.Finish(run, AgentTurnOutcome.Cancelled);
        }
        catch (Exception)
        {
            run.ErrorCode = "ContextPreparationFailed";
            _turnEvents.Finish(run, AgentTurnOutcome.Failed);
        }
        finally
        {
            if (run.Conversation.Turn == run) run.Conversation.Turn = null;
            run.DisposeCancellation();
            if (ReferenceEquals(ActiveConversation, run.Conversation))
            {
                UpdateIdleState();
                NotifyCommands();
            }
            _ = SaveConversationAsync(run.Conversation);
            OnPropertyChanged(nameof(CanChangeModel));
            if (run.ErrorCode is "LocalProfileFallback" or "LocalGpuMemoryInsufficient") await RefreshLocalModelsAsync();
        }
    }

    /// <summary>Reopens a pending approval from its conversation card.</summary>
    [RelayCommand]
    private void OpenApproval(AgentApprovalCardItem? card)
    {
        if (card is { IsPending: true })
        {
            ApprovalRequested?.Invoke(this, card.Approval);
        }
    }

    private bool CanCancelTurn() => ActiveConversation.Turn is not null && State is not AgentChatState.Cancelling && IsBusy;

    /// <summary>Cancels only this tab's turn. Anything already dispatched may have taken effect: no rollback is shown.</summary>
    [RelayCommand(CanExecute = nameof(CanCancelTurn))]
    private async Task CancelTurnAsync()
    {
        if (ActiveConversation.Turn is not { } run)
        {
            return;
        }

        State = AgentChatState.Cancelling;
        if (run.SessionId is not { } sessionId)
        {
            // Cancelling a turn that just finished (and disposed its CTS) is a safe no-op, not an exception.
            await run.RequestCancellationAsync();
            return;
        }

        try
        {
            await _services.Runtime!.CancelTurnAsync(sessionId, run.TurnId, CancellationToken.None);
        }
        catch (AgentRuntimeException exception) when (exception.Code == "UnknownTurn")
        {
            // Already finished: its terminal event decides the state.
        }
        catch (Exception)
        {
            // Interruption not confirmed: stop consuming; the runtime reports OutcomeUnknown if it cannot confirm.
            run.ErrorCode = "CancellationUnconfirmed";
            await run.RequestCancellationAsync();
        }
    }

    private static string? SafeCodeOrNull(string? code) => code is null ? null : SafeCode(code);

    private static string SafeCode(string? code) =>
        code is { Length: > 0 and <= 64 } && code.All(char.IsAsciiLetterOrDigit) ? code : "AgentFailure";

    public async ValueTask DisposeAsync()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        LocalizationViewModel.Current.PropertyChanged -= OnLocalizationChanged;
        foreach (var attachment in _attachments)
        {
            attachment.Dispose();
        }

        _attachments.Clear();
        await _lifetime.CancelAsync();
        if (_reasoningRetentionCleanupTask is { } retentionTask)
            await retentionTask;
        foreach (var conversation in _conversations.Values.ToArray())
        {
            CloseConfirmations(conversation);
            await CloseSessionAsync(conversation);
        }

        _lifetime.Dispose();
    }


    private bool _activeFileRemoved;
    private bool _tabMetadataRemoved;

    /// <summary>Chips above the composer: exactly what the next message carries besides its text.</summary>
    private readonly AgentChatChips _chips = new();
    public ObservableCollection<AgentContextChipViewModel> Chips => _chips.Chips;

    public bool HasChips => Chips.Count > 0;

    public string ContextSummary => Text.Format("agentContextSummary", Chips.Count);

    /// <summary>Chips are sent only to providers that honor them (<see cref="AgentProviderCapabilities.TurnPlan"/>).</summary>
    public bool AreChipsEnabled => IsFeatureAvailable && SupportsTurnPlan;

    /// <summary>Visible explanation when the provider receives only the message text.</summary>
    public bool ShowChipsDisabledNotice => IsFeatureAvailable && SelectedProvider is not null && !SupportsTurnPlan;

    /// <summary>"Arquivo externo…" is offered only when the permissions allow external attachments.</summary>
    public bool CanAttachExternal => AreChipsEnabled && CurrentPermissions is { IsWellFormed: true, DataSending.ExternalAttachments: true };

    /// <summary>Picker of workspace files (filtered by the exclusions of the permissions).</summary>
    public AgentWorkspaceFilePickerViewModel WorkspaceFilePicker { get; }

    /// <summary>
    /// Called by the host when the active tab or its own destination changed (never on explorer selection): automatic
    /// chips follow the tab that will be captured at send time.
    /// </summary>
    public void OnWorkspaceContextChanged()
    {
        if (!_disposed)
        {
            RefreshAutomaticChips();
        }
    }

    /// <summary>Rebuilds the automatic chips from the host snapshot and the permissions (manual chips are kept).</summary>
    private void RefreshAutomaticChips()
    {
        var permissions = CurrentPermissions is { IsWellFormed: true } valid ? valid : null;
        AgentWorkspaceContext context;
        try
        {
            context = _host.CaptureWorkspace();
        }
        catch (Exception)
        {
            context = new AgentWorkspaceContext(_services.Clock.GetUtcNow());
        }

        var wantActive = AreChipsEnabled && permissions is not null && !_activeFileRemoved &&
            permissions.AutomaticContext.ActiveFile && permissions.DataSending.ActiveFile && context.TabId is not null;
        var wantTab = AreChipsEnabled && permissions is not null && !_tabMetadataRemoved &&
            permissions.AutomaticContext.TabMetadata && permissions.DataSending.TabMetadata && context.ConnectionName is not null;

        _chips.UpsertAutomatic(AgentAttachmentKind.ActiveFile, wantActive,
            ActiveFileLabel(context), Text.Resolve("agentChipActive"));
        _chips.UpsertAutomatic(AgentAttachmentKind.TabMetadata, wantTab,
            string.Join(" › ", new[] { context.ConnectionName, context.DatabaseName, context.CollectionName }
                .Where(static part => !string.IsNullOrWhiteSpace(part))), null);
        if (!AreChipsEnabled)
        {
            foreach (var manual in Chips.Where(static chip => !chip.IsAutomatic).ToArray())
            {
                Chips.Remove(manual);
            }
        }

        OnPropertyChanged(nameof(HasChips));
        OnPropertyChanged(nameof(ContextSummary));
        OnPropertyChanged(nameof(AreChipsEnabled));
        OnPropertyChanged(nameof(ShowChipsDisabledNotice));
        OnPropertyChanged(nameof(CanAttachExternal));
        AttachWorkspaceFileCommand.NotifyCanExecuteChanged();
        AttachExternalFileCommand.NotifyCanExecuteChanged();
        ScheduleContextMeasurement();
    }

    private static string ActiveFileLabel(AgentWorkspaceContext context) =>
        !string.IsNullOrWhiteSpace(context.ActiveFileName) ? context.ActiveFileName
        : !string.IsNullOrWhiteSpace(context.ActiveFilePath) ? Path.GetFileName(context.ActiveFilePath)
        : Text.Resolve("agentChipUntitled");

    /// <summary>"×" of a chip: removed for this message only (automatic chips return after sending).</summary>
    [RelayCommand]
    private void RemoveChip(AgentContextChipViewModel? chip)
    {
        if (chip is null || !Chips.Remove(chip))
        {
            return;
        }

        if (chip.IsAutomatic)
        {
            if (chip.Kind == AgentAttachmentKind.ActiveFile)
            {
                _activeFileRemoved = true;
            }
            else
            {
                _tabMetadataRemoved = true;
            }
        }

        OnPropertyChanged(nameof(HasChips));
        OnPropertyChanged(nameof(ContextSummary));
        ComposerFocusRequested?.Invoke(this, EventArgs.Empty);
    }

    private bool CanAttachWorkspaceFile() => AreChipsEnabled && IsIdle;

    /// <summary>"+ Anexar → Arquivo do workspace…": loads the filtered listing for the picker.</summary>
    [RelayCommand(CanExecute = nameof(CanAttachWorkspaceFile))]
    private Task AttachWorkspaceFileAsync()
    {
        var permissions = CurrentPermissions is { IsWellFormed: true } valid ? valid : null;
        return WorkspaceFilePicker.LoadAsync(SessionFolderCandidate(),
            permissions?.Workspace.EffectiveExclusions ?? AgentWorkspacePermissions.DefaultExclusions,
            permissions is { DataSending.WorkspaceFiles: true }, _lifetime.Token);
    }

    /// <summary>Adds the file chosen in the workspace picker. A refusal is shown on the chip itself.</summary>
    public AgentContextChipViewModel? AddWorkspaceFile(string path)
    {
        if (!AreChipsEnabled || string.IsNullOrWhiteSpace(path))
        {
            return null;
        }

        var permissions = CurrentPermissions is { IsWellFormed: true } valid ? valid : null;
        var folder = SessionFolderCandidate();
        var chip = new AgentContextChipViewModel(AgentAttachmentKind.WorkspaceFile, Path.GetFileName(path), null, path, isAutomatic: false);
        if (!AgentWorkspacePaths.TryResolveInside(folder, path,
                permissions?.Workspace.EffectiveExclusions ?? AgentWorkspacePermissions.DefaultExclusions,
                out _, out var relative, out var error, _services.PathProbe))
        {
            chip.Error = error switch
            {
                AgentWorkspacePathError.NoWorkspace => AgentAttachmentError.NoWorkspace,
                AgentWorkspacePathError.Excluded => AgentAttachmentError.Excluded,
                AgentWorkspacePathError.InvalidExclusion => AgentAttachmentError.InvalidExclusion,
                AgentWorkspacePathError.UnsafePath => AgentAttachmentError.UnsafePath,
                AgentWorkspacePathError.OutsideWorkspace or AgentWorkspacePathError.LinkTraversal => AgentAttachmentError.OutsideWorkspace,
                _ => AgentAttachmentError.InvalidPath,
            };
        }
        else
        {
            chip.Qualifier = Path.GetDirectoryName(relative.Replace('/', Path.DirectorySeparatorChar)) is { Length: > 0 } directory
                ? directory.Replace(Path.DirectorySeparatorChar, '/')
                : null;
            if (permissions is not { DataSending.WorkspaceFiles: true })
            {
                chip.Error = AgentAttachmentError.NotPermitted;
            }
        }

        if (Chips.Any(existing => existing.Kind == chip.Kind && string.Equals(existing.Path, chip.Path, StringComparison.OrdinalIgnoreCase)))
        {
            return null;
        }

        Chips.Add(chip);
        OnPropertyChanged(nameof(HasChips));
        OnPropertyChanged(nameof(ContextSummary));
        ComposerFocusRequested?.Invoke(this, EventArgs.Empty);
        return chip;
    }

    private bool CanAttachExternalFile() => CanAttachExternal && IsIdle;

    /// <summary>"+ Anexar → Arquivo externo…": the view opens the native dialog (only when permitted).</summary>
    [RelayCommand(CanExecute = nameof(CanAttachExternalFile))]
    private void AttachExternalFile() => ExternalFilePickRequested?.Invoke(this, EventArgs.Empty);

    /// <summary>Adds a file picked in the native dialog. Only its file name is ever shown or persisted.</summary>
    public AgentContextChipViewModel? AddExternalFile(string path)
    {
        if (!CanAttachExternal || string.IsNullOrWhiteSpace(path) ||
            Chips.Any(existing => string.Equals(existing.Path, path, StringComparison.OrdinalIgnoreCase)))
        {
            return null;
        }

        var permissions = CurrentPermissions!;
        var chip = new AgentContextChipViewModel(AgentAttachmentKind.ExternalFile, Path.GetFileName(path), null, path, isAutomatic: false);
        var check = AgentWorkspacePaths.CheckFile(path, SessionFolderCandidate(), permissions.Workspace.EffectiveExclusions, _services.PathProbe);
        if (check == AgentWorkspacePathError.Excluded)
        {
            chip.Error = AgentAttachmentError.Excluded;
        }
        else if (check != AgentWorkspacePathError.None)
        {
            chip.Error = AgentAttachmentError.InvalidPath;
        }

        Chips.Add(chip);
        OnPropertyChanged(nameof(HasChips));
        OnPropertyChanged(nameof(ContextSummary));
        ComposerFocusRequested?.Invoke(this, EventArgs.Empty);
        return chip;
    }

    /// <summary>After a send: manual chips are consumed and removed automatic chips come back.</summary>
    private void ResetChipsAfterSend()
    {
        foreach (var manual in Chips.Where(static chip => !chip.IsAutomatic).ToArray())
        {
            Chips.Remove(manual);
        }

        _activeFileRemoved = false;
        _tabMetadataRemoved = false;
        RefreshAutomaticChips();
    }



    private long _contextMeasurementGeneration;
    private AgentContextMeasurement? _contextMeasurement;
    public Task ContextMeasurementCompletion { get; private set; } = Task.CompletedTask;
    public AgentContextMeasurement? ContextMeasurement => _contextMeasurement;
    public string ContextMetricsSummary => _contextMeasurement is { } measured
        ? Text.Format("agentContextSizeSummary", Chips.Count, measured.MeasuredBytes / 1024d) +
            (measured.IsComplete ? "" : " · " + Text.Resolve("agentMetricPending"))
        : Text.Resolve("agentMetricPending");
    public string ContextMetricsDetails => AgentMetricText.Context(_contextMeasurement, sent: false);
    public string UsageDetails => AgentMetricText.Usage(ActiveConversation,
        Providers.FirstOrDefault(provider => string.Equals(provider.ProviderId, ActiveConversation.ProviderId, StringComparison.Ordinal))
            ?.Presentation.DisplayName ?? ActiveConversation.ProviderId);

    private void ScheduleContextMeasurement()
    {
        if (_disposed) return;
        var generation = ++_contextMeasurementGeneration;
        _contextMeasurement = null;
        NotifyMetricProperties();
        // Capture on the owning UI thread before asynchronous work. No file contents are read for a preview.
        try
        {
            var context = _host.CaptureWorkspace();
            var permissions = AgentContextMeasurementSnapshot.FreezePermissions(CurrentPermissions);
            var message = ComposerText.Trim();
            var conversationId = ActiveConversation.Id;
            var mode = SelectedMode.Mode;
            var external = IsExternalDestination;
            var supportsPlan = SupportsTurnPlan;
            var facts = CapturePlatformFacts(permissions?.Workspace.UseFilesFolder == true ? context.WorkspaceFolder : null);
            var chipRequests = Chips.Select(static chip => chip.ToRequest()).ToArray();
            var pending = Chips.Count(static chip => !chip.IsAutomatic && chip.Error is null);
            var refused = Chips.Count(static chip => chip.Error is not null);
            var memoryRequests = chipRequests.Where(static request => request.Kind is AgentAttachmentKind.ActiveFile or AgentAttachmentKind.TabMetadata).ToArray();
            ContextMeasurementCompletion = MeasurePreviewAsync();

            async Task MeasurePreviewAsync()
            {
                try
                {
                    await Task.Delay(TimeSpan.FromMilliseconds(250), _services.Clock, _lifetime.Token).ConfigureAwait(false);
                    if (generation != Volatile.Read(ref _contextMeasurementGeneration)) return;
                    AgentContextMeasurement measured;
                    if (supportsPlan && permissions is { IsWellFormed: true })
                    {
                        if (!permissions.Workspace.UseFilesFolder) context = context with { WorkspaceFolder = null };
                        var resolution = await AgentAttachmentResolver.ResolveAsync(memoryRequests, context, permissions, message,
                            _lifetime.Token, pathProbe: _services.PathProbe, requireExternalDestinationConsent: external).ConfigureAwait(false);
                        var plan = AgentModePolicy.Plan(mode, permissions, facts,
                            requireExternalDestinationConsent: external);
                        var prompt = AgentSystemPromptBuilder.Build(new AgentSystemPromptContext(plan, context.WorkspaceFolder,
                            permissions.DataSending.ActiveFile ? context.ActiveFileName : null));
                        measured = AgentContextMeasurement.Capture(new AgentTurnRequest(AgentTurnId.New(), message, context.TabId ?? "", context.DocumentVersion ?? 0)
                            { SystemPrompt = prompt, Attachments = resolution.Attachments }) with
                            { PendingItems = pending, FailedItems = refused + resolution.Failures.Count };
                    }
                    else measured = AgentContextMeasurement.Capture(new AgentTurnRequest(AgentTurnId.New(), message, "", 0));
                    await AgentUiDispatch.RunOnUiAsync(() =>
                    {
                        if (_disposed || generation != _contextMeasurementGeneration || conversationId != ActiveConversation.Id)
                            return Task.FromResult(false);
                        _contextMeasurement = measured;
                        NotifyMetricProperties();
                        return Task.FromResult(true);
                    }).ConfigureAwait(false);
                }
                catch (OperationCanceledException) when (_lifetime.IsCancellationRequested) { }
                catch (Exception)
                {
                    AgentUiDispatch.Post(() =>
                    {
                        if (_disposed || generation != _contextMeasurementGeneration) return;
                        _contextMeasurement = new AgentContextMeasurement(0, 0, 0, [], FailedItems: 1);
                        NotifyMetricProperties();
                    });
                }
            }
        }
        catch (Exception)
        {
            _contextMeasurement = new AgentContextMeasurement(0, 0, 0, [], FailedItems: 1);
            NotifyMetricProperties();
        }
    }

    private void NotifyMetricProperties()
    {
        OnPropertyChanged(nameof(ContextMeasurement));
        OnPropertyChanged(nameof(ContextMetricsSummary));
        OnPropertyChanged(nameof(ContextMetricsDetails));
        OnPropertyChanged(nameof(UsageDetails));
    }



    private readonly AutocompleteSettingsViewModel? _localSettings;
    private LocalModelOption[] _packages = [];
    private PackageChoice[] _choices = [];
    private string[] _labels = [];
    private string? _choice;
    private string? _modelError;
    private bool _changingPackage;
    internal Task PackageChange { get; private set; } = Task.CompletedTask;
    private bool _catalogReady;
    private bool _missingPackage;
    private int _discovery;

    private bool UsesLocalPicker => _localSettings is not null && SelectedProvider?.ProviderId == LocalAgentProvider.Id;
    private bool IsLocalChoiceReady => !UsesLocalPicker || (!_changingPackage && _catalogReady);
    public bool CanChangeModel => CanChangeProvider && (!UsesLocalPicker ||
        !_conversations.Values.Any(item => item.ProviderId == LocalAgentProvider.Id && item.IsBusy));

    // The provider's model ID remains independent of the localized label and the installation folder.
    public IEnumerable<string> ModelChoices => UsesLocalPicker ? _labels : Models;
    public string? ModelChoice
    {
        get => UsesLocalPicker ? _choice : SelectedModel;
        set
        {
            if (_updatingModelCatalog || value is null || value == ModelChoice) return;
            if (!UsesLocalPicker) { if (Models.Contains(value)) SelectedModel = value; return; }
            if (CanChangeModel && _choices.FirstOrDefault(choice => choice.Label == value) is { } choice)
                PackageChange = ChangePackageAsync(choice);
            else OnPropertyChanged(nameof(ModelChoice));
        }
    }

    public string? ModelCaption
    {
        get
        {
            if (!UsesLocalPicker || ModelChoice is not { } label) return ModelChoice;
            if (_missingPackage && !_changingPackage) return Text.Resolve("notFound");
            return label.StartsWith("Kapi ", StringComparison.Ordinal) ? label.Split(" — ", 2)[0] : label;
        }
    }

    public string? ModelHint => UsesLocalPicker && _localSettings!.SavedSettings.AgentProfile.Length > 0
        ? ModelChoice + Environment.NewLine + _localSettings.AgentProfileWarning : ModelChoice;
    public string? ModelNotice => !UsesLocalPicker ? null : _modelError ??
        (_missingPackage ? ModelChoice : _localSettings!.SavedSettings.AgentProfile.Length > 0 ? Text.Resolve("agentFixedModel") : null);
    public bool HasModelNotice => !string.IsNullOrEmpty(ModelNotice);

    private void NotifyModelChoices()
    {
        OnPropertyChanged(nameof(ModelChoices));
        OnPropertyChanged(nameof(ModelChoice));
        OnPropertyChanged(nameof(ModelHint));
        OnPropertyChanged(nameof(ModelCaption));
        OnPropertyChanged(nameof(ModelNotice));
        OnPropertyChanged(nameof(HasModelNotice));
        OnPropertyChanged(nameof(CanChangeProvider));
        OnPropertyChanged(nameof(CanChangeModel));
        OnPropertyChanged(nameof(HasModels));
        SendCommand.NotifyCanExecuteChanged();
    }

    private void RebuildLocalChoices()
    {
        if (!UsesLocalPicker) return;
        var settings = _localSettings!.SavedSettings;
        var projection = AgentLocalModelChoices.Project(_packages, settings, () => SelectedModel, Text.Resolve);
        _choices = projection.Choices.ToArray();
        _choice = projection.Choice;
        var labels = projection.Choices.Select(item => item.Label).ToList();
        if (_choice is null)
        {
            _choice = projection.Missing ? projection.Configured + " · " + Text.Resolve("notFound") : SelectedModel;
            if (_choice is not null && !labels.Contains(_choice)) labels.Insert(0, _choice);
        }
        _labels = labels.ToArray();
        _missingPackage = projection.Missing;
        _catalogReady = !projection.Missing;
        NotifyModelChoices();
    }

    public async Task RefreshLocalModelsAsync(bool checkForChanges = false)
    {
        if (_changingPackage) return;
        await ReadLocalModelsAsync(checkForChanges);
    }

    private async Task ReadLocalModelsAsync(bool checkForChanges)
    {
        if (!UsesLocalPicker || _disposed) return;
        if (!checkForChanges)
        {
            _catalogReady = false;
            SendCommand.NotifyCanExecuteChanged();
        }
        var version = ++_discovery;
        try
        {
            var packages = await _localSettings!.DiscoverAgentPackagesAsync(_lifetime.Token);
            if (version != _discovery || _disposed || !UsesLocalPicker) return;
            if (checkForChanges && _modelError is null && _catalogReady && packages.Select(p => (p.Reference, p.Title))
                .SequenceEqual(_packages.Select(p => (p.Reference, p.Title)))) return;
            await _services.Catalog!.RefreshProviderAsync(LocalAgentProvider.Id, _lifetime.Token);
            if (version != _discovery || _disposed || !UsesLocalPicker) return;
            _packages = packages;
            _modelError = null;
            ReloadProviders();
            if (UsesLocalPicker && SelectedProvider is { } local) RestoreReasoning(local);
            RebuildLocalChoices();
        }
        catch (Exception)
        {
            if (_disposed || version != _discovery || !UsesLocalPicker) return;
            _modelError = Text.Resolve("agentRefreshFailed");
            _catalogReady = false;
            NotifyModelChoices();
        }
    }

    private async Task ChangePackageAsync(PackageChoice choice)
    {
        _changingPackage = true;
        _choice = choice.Label;
        ++_discovery;
        NotifyModelChoices();
        try
        {
            await _localSettings!.SelectAgentPackageAsync(choice.Package, choice.Automatic, _lifetime.Token);
            _catalogReady = false;
            await ReadLocalModelsAsync(false);
            if (!_disposed && UsesLocalPicker) _host.OnPanelPreferencesChanged();
        }
        catch (Exception)
        {
            if (_disposed) return;
            _modelError = Text.Resolve("autocompleteNotSaved");
            // A synchronous failure can occur inside ComboBox's write to the binding.
            await Task.Yield();
            _choice = null;
            OnPropertyChanged(nameof(ModelChoice));
            RebuildLocalChoices();
        }
        finally
        {
            _changingPackage = false;
            NotifyModelChoices();
        }
    }



    private readonly Dictionary<string, PermissionsSlot> _permissions = new(StringComparer.Ordinal);

    /// <summary>Permissions of the selected provider, when readable (NotFound = defaults, which carry no consent).</summary>
    public AgentProviderPermissions? CurrentPermissions =>
        SelectedProvider is { } provider && _permissions.TryGetValue(provider.ProviderId, out var slot) ? slot.Value : null;

    private PermissionsSlot? CurrentSlot =>
        SelectedProvider is { } provider && _permissions.TryGetValue(provider.ProviderId, out var slot) ? slot : null;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsSendBlocked), nameof(IsComposerVisible), nameof(SendBlockText), nameof(SendBlockActionText),
        nameof(HasSendBlockAction), nameof(IsComposerEnabled))]
    [NotifyCanExecuteChangedFor(nameof(SendCommand))]
    private AgentSendBlock _sendBlock;

    /// <summary>The composer is replaced by the call-to-action card (no partial send).</summary>
    public bool IsSendBlocked => SendBlock is not (AgentSendBlock.None or AgentSendBlock.Loading);

    public bool IsComposerVisible => !IsSendBlocked;

    public bool IsComposerEnabled => IsFeatureAvailable && SendBlock == AgentSendBlock.None;

    public string SendBlockText => SendBlock switch
    {
        AgentSendBlock.ConsentMissing => Text.Format("agentBlockConsent", SelectedProvider?.Presentation.DisplayName ?? ""),
        AgentSendBlock.InvalidPermissions => Text.Resolve("agentBlockInvalid"),
        AgentSendBlock.PermissionsUnreadable => Text.Format("agentBlockUnreadable", CurrentSlot?.ErrorCode ?? "DocumentUnreadable"),
        AgentSendBlock.PermissionsUnavailable => Text.Resolve("agentBlockUnavailable"),
        AgentSendBlock.Loading => Text.Resolve("agentBlockLoading"),
        _ => "",
    };

    public string SendBlockActionText => Text.Resolve(SendBlock == AgentSendBlock.ConsentMissing
        ? "agentBlockConfigure"
        : "agentBlockOpenPermissions");

    public bool HasSendBlockAction => SendBlock is AgentSendBlock.ConsentMissing or AgentSendBlock.InvalidPermissions or
        AgentSendBlock.PermissionsUnreadable;

    /// <summary>Opens the Permissions window at the section that resolves the block.</summary>
    [RelayCommand]
    private void ResolveSendBlock() => PermissionsRequested?.Invoke(this,
        SendBlock == AgentSendBlock.ConsentMissing ? AgentPermissionsViewModel.SectionDataSending : null);

    /// <summary>Link "Permissões" of the summary line.</summary>
    [RelayCommand]
    private void OpenPermissions() => PermissionsRequested?.Invoke(this, null);

    /// <summary>Platform facts for the policy, captured on the UI thread.</summary>
    /// <remarks>
    /// Product tools can arrive through the shared MCP channel or through a provider's separately declared custom-tool
    /// channel. Do not infer the latter from MCP availability; the catalog capability is the provider-neutral contract.
    /// </remarks>
    private bool ProductToolsAvailable => _services.McpChannels?.ProductToolsAvailable == true ||
        SelectedProvider?.Presentation.SupportsToolCalling == true;

    private AgentPlatformFacts CapturePlatformFacts(string? folder) => new(
        AgentWorkspacePaths.TryGetWorkspaceRoot(folder, out _, _services.PathProbe),
        ProductToolsAvailable,
        SelectedProvider?.Presentation.SupportsNativeTools == true);

    /// <summary>
    /// Recomputes the send block from the persisted permissions and <see cref="AgentModePolicy"/> (the only place that
    /// decides; the UI only maps its <see cref="AgentTurnBlockReason"/> to a call to action).
    /// </summary>
    private void RefreshSendBlock()
    {
        OnPropertyChanged(nameof(PermissionsSummary));
        OnPropertyChanged(nameof(HasPermissionsSummary));
        OnPropertyChanged(nameof(ActivePersistenceText));
        OnPropertyChanged(nameof(HasActivePersistenceText));
        OnPropertyChanged(nameof(ActivePersistenceIsError));
        OnPropertyChanged(nameof(ShowStatusArea));
        OnPropertyChanged(nameof(CanAttachExternal));
        OnPropertyChanged(nameof(IsHistoryDisabled));
        OnPropertyChanged(nameof(ActivePersistenceText));
        OnPropertyChanged(nameof(HasActivePersistenceText));
        OnPropertyChanged(nameof(ActivePersistenceIsError));
        AttachExternalFileCommand.NotifyCanExecuteChanged();
        if (SelectedProvider is not { } provider || !IsFeatureAvailable)
        {
            SendBlock = AgentSendBlock.None;
            return;
        }

        var turnPlan = provider.Presentation.SupportsTurnPlan;
        if (!turnPlan && !provider.IsExternal)
        {
            // A local provider without plan support receives only the message: no external destination to consent to.
            SendBlock = AgentSendBlock.None;
            return;
        }

        if (_services.Permissions is null)
        {
            SendBlock = AgentSendBlock.PermissionsUnavailable;
            return;
        }

        if (!_permissions.TryGetValue(provider.ProviderId, out var slot) || (slot.Value is null && slot.Failure is null))
        {
            SendBlock = AgentSendBlock.Loading;
            return;
        }

        if (slot.Value is not { } permissions)
        {
            SendBlock = AgentSendBlock.PermissionsUnreadable;
            return;
        }

        if (turnPlan)
        {
            var plan = AgentModePolicy.Plan(SelectedMode.Mode, permissions,
                CapturePlatformFacts(SessionFolderCandidate()), requireExternalDestinationConsent: provider.IsExternal);
            SendBlock = plan.BlockReason switch
            {
                AgentTurnBlockReason.ConsentMissing => AgentSendBlock.ConsentMissing,
                AgentTurnBlockReason.InvalidPermissions => AgentSendBlock.InvalidPermissions,
                _ => AgentSendBlock.None,
            };
            return;
        }

        SendBlock = !permissions.IsWellFormed ? AgentSendBlock.InvalidPermissions
            : !permissions.HasExternalDestinationConsent ? AgentSendBlock.ConsentMissing
            : AgentSendBlock.None;
    }

    /// <summary>Loads the permissions of a provider once (subsequent calls reuse the slot unless forced).</summary>
    private Task EnsurePermissionsAsync(string providerId, bool force = false)
    {
        if (string.IsNullOrWhiteSpace(providerId) || _services.Permissions is null)
        {
            RefreshSendBlock();
            return Task.CompletedTask;
        }

        if (!force && _permissions.TryGetValue(providerId, out var existing))
        {
            return existing.Loading ?? Task.CompletedTask;
        }

        var slot = new PermissionsSlot();
        _permissions[providerId] = slot;
        slot.Loading = LoadPermissionsAsync(providerId, slot);
        RefreshSendBlock();
        return slot.Loading;
    }

    private async Task LoadPermissionsAsync(string providerId, PermissionsSlot slot)
    {
        AgentPersistenceResult<AgentProviderPermissions> result;
        try
        {
            result = await _services.Permissions!.LoadAsync(providerId, _lifetime.Token);
        }
        catch (OperationCanceledException) when (_lifetime.IsCancellationRequested)
        {
            return;
        }
        catch (Exception)
        {
            result = AgentPersistenceResult.Failure<AgentProviderPermissions>(AgentPersistenceStatus.Failed, "StoreFailed");
        }

        if (!ReferenceEquals(_permissions.GetValueOrDefault(providerId), slot))
        {
            return; // A newer load (e.g. after saving) replaced this slot.
        }

        switch (result.Status)
        {
            case AgentPersistenceStatus.Succeeded:
                slot.Value = result.Value;
                break;
            case AgentPersistenceStatus.NotFound:
                slot.Value = AgentProviderPermissions.Default(providerId);
                break;
            default:
                // Unreadable, newer format or store failure: visible, and never replaced by permissive defaults.
                slot.Failure = result.Status;
                slot.ErrorCode = SafeCodeOrNull(result.ErrorCode) ?? result.Status.ToString();
                break;
        }

        slot.Loading = null;
        OnPermissionsChanged(providerId);
    }

    /// <summary>The Permissions window saved (or erased history for) a provider: adopt the stored copy.</summary>
    public void OnPermissionsSaved(AgentProviderPermissions stored)
    {
        ArgumentNullException.ThrowIfNull(stored);
        _permissions[stored.ProviderId] = new PermissionsSlot { Value = stored };
        OnPermissionsChanged(stored.ProviderId);
    }

    private void OnPermissionsChanged(string providerId)
    {
        if (SelectedProvider?.ProviderId == providerId)
        {
            _readScopeCache = null;
            if (!_copilotModelChoiceRequired && SelectedModel is null && CurrentPermissions?.DefaultModel is { } model && Models.Contains(model))
            {
                SelectedModel = model;
            }

            RefreshSendBlock();
            RefreshAutomaticChips();
            RefreshReadScope();
        }

        // Conversations waiting for a decision about KeepHistory are saved now (or get the opt-out notice).
        foreach (var conversation in _conversations.Values.Where(c => c.ProviderId == providerId && !c.IsEmpty))
        {
            _ = SaveConversationAsync(conversation);
        }

        if (string.Equals(providerId, LocalAgentProvider.Id, StringComparison.Ordinal))
            _ = CleanupExpiredReasoningAsync();
    }

    public AgentPermissionsViewModel CreatePermissionsViewModel(string? providerId = null, string? section = null)
    {
        var provider = Providers.FirstOrDefault(candidate => candidate.ProviderId == providerId) ?? SelectedProvider;
        return new AgentPermissionsViewModel(
            _services.Permissions, _services.Conversations, provider?.ProviderId ?? "",
            provider?.Presentation.DisplayName ?? "", _host.WorkspaceFolder, _host.ListConnections(),
            _services.McpChannels?.ProductToolsAvailable == true || provider?.Presentation.SupportsToolCalling == true,
            _services.Clock, section,
            hasWorkspaceFolder: AgentWorkspacePaths.TryGetWorkspaceRoot(_host.WorkspaceFolder, out _, _services.PathProbe))
        {
            Saved = OnPermissionsSaved,
            EraseHistory = EraseProviderHistoryAsync,
        };
    }

    // ---- Summary line ("Externo · leitura MongoDB · arquivos do workspace"). ----

    public string PermissionsSummary
    {
        get
        {
            if (SelectedProvider is not { } provider)
            {
                return "";
            }

            var parts = new List<string> { provider.DestinationText };
            var slot = CurrentSlot;
            if (slot?.Value is not { } permissions)
            {
                parts.Add(Text.Resolve(slot?.Failure is not null ? "agentSummaryUnreadable" : "agentSummaryLoading"));
                return string.Join(" · ", parts);
            }

            if (!provider.Presentation.SupportsTurnPlan)
            {
                parts.Add(Text.Resolve("agentSummaryMessageOnly"));
            }
            else
            {
                var productTools = ProductToolsAvailable;
                if (productTools && (permissions.EnabledReadTools ?? []).Any(static tool =>
                        AgentProductToolNames.CategoryOf(tool) == AgentConfirmationCategories.MongoMetadataRead))
                {
                    parts.Add(Text.Resolve("agentSummaryMongoRead"));
                }

                if (permissions.NativeFileRead && permissions.DataSending.WorkspaceFiles && permissions.Workspace.UseFilesFolder)
                {
                    parts.Add(Text.Resolve("agentSummaryWorkspaceFiles"));
                }

                if (permissions.DataSending.ExternalAttachments)
                {
                    parts.Add(Text.Resolve("agentSummaryExternalFiles"));
                }

                if (!productTools)
                {
                    parts.Add(Text.Format("agentSummaryToolsUnavailable", Branding.ProductName));
                }
            }

            if (!permissions.KeepHistory)
            {
                parts.Add(Text.Resolve("agentSummaryNoHistory"));
            }

            return string.Join(" · ", parts);
        }
    }

    public bool HasPermissionsSummary => PermissionsSummary.Length > 0;

    // ---- Automatic availability (P7-CL7-06). ----

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AvailabilityText), nameof(IsAvailabilityFailure), nameof(IsCheckingAvailability),
        nameof(ShowAvailabilityRetry), nameof(AvailabilityActionText), nameof(ShowRefreshProviders))]
    [NotifyCanExecuteChangedFor(nameof(RetryAvailabilityCommand))]
    private AgentProviderAvailability? _availability;

    public bool IsCheckingAvailability => Availability?.State == AgentProviderAvailabilityState.Checking;

    public bool IsAvailabilityFailure => Availability?.IsFailure == true;

    /// <summary>"Tentar novamente" on failures; "Verificar disponibilidade" when a vault-reading provider was not checked.</summary>
    public bool ShowAvailabilityRetry => _services.Availability is not null && SelectedProvider is { } provider &&
        !IsCheckingAvailability && (IsAvailabilityFailure || (Availability is null && !provider.Presentation.IsAvailable));

    public string AvailabilityActionText => Text.Resolve(IsAvailabilityFailure ? "agentAvailabilityRetry" : "agentRefreshProviders");

    public string AvailabilityText
    {
        get
        {
            if (SelectedProvider is not { } provider)
            {
                return "";
            }

                var cli = _services.CliAccountPresentation?.Describe(provider.ProviderId)?.CliName ?? provider.Presentation.DisplayName;
            return Availability?.State switch
            {
                AgentProviderAvailabilityState.Checking => Text.Resolve("agentAvailabilityChecking"),
                AgentProviderAvailabilityState.NotChecked => Text.Resolve("agentAvailabilityExplicitCheckRequired"),
                AgentProviderAvailabilityState.Available => Text.Resolve("agentAvailabilityAvailable"),
                AgentProviderAvailabilityState.NotConnected => Text.Resolve("agentAvailabilityNotConnected"),
                AgentProviderAvailabilityState.CliMissing => Text.Format("agentAvailabilityCliMissing", cli),
                AgentProviderAvailabilityState.Failed when Availability.TimedOut => Text.Resolve("agentAvailabilityTimedOut"),
                AgentProviderAvailabilityState.Failed => Text.Resolve("agentAvailabilityFailed"),
                _ => provider.Presentation.IsAvailable ? Text.Resolve("agentAvailabilityAvailable") : provider.AvailabilityText,
            };
        }
    }

    /// <summary>
    /// Background check of the selected provider (panel opened, provider switched). Automatic checks run only for
    /// providers whose check reads no vault slot (no API key): an OS vault prompt never appears unrequested.
    /// </summary>
    public void StartAutomaticAvailabilityCheck()
    {
        if (_services.Availability is not { } service || SelectedProvider is not { } provider || _disposed)
        {
            return;
        }

        if (service.Current(provider.ProviderId) is { } known)
        {
            Availability = known;
        }
        else
        {
            Availability = null;
        }

        if (provider.RequiresApiKey && !provider.UsesOfficialCli)
        {
            return;
        }

        _ = ObserveAvailabilityAsync(service.CheckAsync(provider.ProviderId));
    }

    private bool CanRetryAvailability() => _services.Availability is not null && SelectedProvider is not null && !IsCheckingAvailability;

    /// <summary>"Tentar novamente": an explicit, forced check of the selected provider (may read its vault slot).</summary>
    [RelayCommand(CanExecute = nameof(CanRetryAvailability))]
    private Task RetryAvailabilityAsync() =>
        SelectedProvider is { } provider && _services.Availability is { } service
            ? ObserveAvailabilityAsync(service.CheckAsync(provider.ProviderId, force: true))
            : Task.CompletedTask;

    private static async Task ObserveAvailabilityAsync(Task<AgentProviderAvailability> check)
    {
        try
        {
            await check;
        }
        catch (Exception)
        {
            // The service never throws for check failures; a defect leaves the previous state.
        }
    }

    private void OnAvailabilityChanged(object? sender, AgentProviderAvailability availability) => AgentUiDispatch.Post(() =>
    {
        if (_disposed || SelectedProvider?.ProviderId != availability.ProviderId)
        {
            return;
        }

        Availability = availability;
        if (availability.State != AgentProviderAvailabilityState.Checking)
        {
            // The refreshed presentation (availability, auth, models, capabilities) comes from the catalog snapshot.
            ReloadProvidersIfChanged();
            // A timeout/policy result can leave the catalog object unchanged; resolve any pending restored model
            // against the terminal check state instead of retaining an unknown model indefinitely.
            LoadModels(SelectedModel);
            UpdateIdleState();
        }
    });



    /// <summary>Same bound as the store (per provider): beyond it new conversations are not kept.</summary>
    public const int MaximumStoredConversations = 200;

    private IReadOnlyList<AgentHistoryItemViewModel> _history = [];
    private readonly ConcurrentDictionary<Guid, byte> _erasedConversationIds = new();
    private Task? _reasoningRetentionCleanupTask;

    // ---- Lifecycle. ----

    private async Task InitializeAsync()
    {
        await Task.Yield();
        if (_disposed)
        {
            return;
        }

        if (SelectedProvider is { } provider)
        {
            await EnsurePermissionsAsync(provider.ProviderId);
        }

        await EnsurePermissionsAsync(LocalAgentProvider.Id);

        await CleanupExpiredReasoningAsync();
        _reasoningRetentionCleanupTask = RunReasoningRetentionCleanupAsync();

        if (_initialPreferences?.ActiveConversationId is { } conversationId && _services.Conversations is not null)
        {
            await OpenConversationAsync(conversationId, restoring: true);
        }

        await RefreshLocalModelsAsync();
        StartAutomaticAvailabilityCheck();
    }

    private void AttachPorts()
    {
        if (_services.Confirmations is { } confirmations)
        {
            _attachments.Add(confirmations.Attach(OnConfirmationRequestedAsync));
        }

        if (_services.Proposals is { } proposals)
        {
            proposals.ProposalAdded += OnProposalAdded;
            proposals.ProposalUpdated += OnProposalUpdated;
            proposals.ReviewRequested += OnProposalReviewRequested;
            _attachments.Add(new AgentChatUnsubscriber(() =>
            {
                proposals.ProposalAdded -= OnProposalAdded;
                proposals.ProposalUpdated -= OnProposalUpdated;
                proposals.ReviewRequested -= OnProposalReviewRequested;
            }));
        }

        if (_services.Availability is { } availability)
        {
            availability.Changed += OnAvailabilityChanged;
            _attachments.Add(new AgentChatUnsubscriber(() => availability.Changed -= OnAvailabilityChanged));
        }
    }

    /// <summary>Panel state for the workspace session (the host adds open/width).</summary>
    public AgentPanelPreferences CapturePreferences() => new()
    {
        SelectedProviderId = SelectedProvider?.ProviderId,
        SelectedModelId = SelectedModel,
        SelectedMode = SelectedMode.Mode,
        ActiveConversationId = ActiveConversation.Revision > 0 ? ActiveConversation.Id : null,
        ReasoningByProvider = _reasoningPreferences.Count == 0 ? null : new(_reasoningPreferences, StringComparer.Ordinal),
    };

    private AgentChatConversation CreateConversation(string providerId, string? modelId)
    {
        var conversation = new AgentChatConversation(Guid.NewGuid(), providerId, modelId,
            SelectedMode.Mode, _services.Clock.GetUtcNow());
        _conversations[conversation.Id] = conversation;
        return conversation;
    }

    private void WatchConversation(AgentChatConversation conversation) =>
        conversation.PropertyChanged += (sender, e) =>
        {
            if (!ReferenceEquals(sender, ActiveConversation))
            {
                return;
            }

            switch (e.PropertyName)
            {
                case nameof(AgentChatConversation.DisplayTitle):
                    OnPropertyChanged(nameof(ConversationTitle));
                    break;
                case nameof(AgentChatConversation.PersistenceText) or nameof(AgentChatConversation.PersistenceIsError):
                    OnPropertyChanged(nameof(ActivePersistenceText));
                    OnPropertyChanged(nameof(HasActivePersistenceText));
                    OnPropertyChanged(nameof(ActivePersistenceIsError));
                    OnPropertyChanged(nameof(ShowStatusArea));
                    break;
                case nameof(AgentChatConversation.IsEmpty):
                    OnPropertyChanged(nameof(IsEmpty));
                    OnPropertyChanged(nameof(ShowEmptyInvitation));
                    OnPropertyChanged(nameof(ActivePersistenceText));
                    OnPropertyChanged(nameof(HasActivePersistenceText));
                    OnPropertyChanged(nameof(ShowStatusArea));
                    NewConversationCommand.NotifyCanExecuteChanged();
                    break;
            }
        };

    /// <summary>Shows another conversation. The previous one keeps running if it has a turn (its results stay there).</summary>
    private void ActivateConversation(AgentChatConversation conversation)
    {
        if (ReferenceEquals(conversation, ActiveConversation))
        {
            return;
        }

        var previous = ActiveConversation;
        if (!_conversations.ContainsKey(conversation.Id))
        {
            _conversations[conversation.Id] = conversation;
        }

        WatchConversation(conversation);
        ActiveConversation = conversation;
        // An idle, empty conversation that is left behind is dropped (it was never stored).
        if (previous is { IsEmpty: true, IsBusy: false, Revision: 0 })
        {
            _conversations.Remove(previous.Id);
            _ = CloseSessionAsync(previous);
        }

        // Selectors follow the conversation shown (its own provider, model and mode).
        _suppressProviderSwitch = true;
        try
        {
            if (Providers.FirstOrDefault(p => p.ProviderId == conversation.ProviderId) is { } provider &&
                !ReferenceEquals(provider, SelectedProvider))
            {
                SelectedProvider = provider;
                LoadModels(conversation.ModelId);
            }
            else if (conversation.ModelId is { } model)
            {
                LoadModels(model);
            }

            if (Modes.FirstOrDefault(option => option.Mode == conversation.Mode) is { } mode)
            {
                SelectedMode = mode;
            }
        }
        finally
        {
            _suppressProviderSwitch = false;
        }

        StatusDetail = null;
        _readScopeCache = null;
        if (SelectedProvider is { } selected)
        {
            _ = EnsurePermissionsAsync(selected.ProviderId);
        }

        RefreshSendBlock();
        RefreshAutomaticChips();
        UpdateIdleState();
        if (UsesLocalPicker && !_catalogReady) _ = RefreshLocalModelsAsync();
        _host.OnPanelPreferencesChanged();
    }

    private bool CanStartNewConversation() => IsFeatureAvailable && !(ActiveConversation.IsEmpty && ActiveConversation.Revision == 0);

    /// <summary>"Nova conversa": the current one stays in the history (and keeps its running turn, if any).</summary>
    [RelayCommand(CanExecute = nameof(CanStartNewConversation))]
    private void NewConversation()
    {
        ActivateConversation(CreateConversation(SelectedProvider?.ProviderId ?? "", SelectedModel));
        ComposerFocusRequested?.Invoke(this, EventArgs.Empty);
    }

    // ---- History flyout. ----

    public ObservableCollection<AgentHistoryItemViewModel> HistoryItems { get; } = [];

    [ObservableProperty] private string _historySearch = "";

    [ObservableProperty] private bool _isHistoryLoading;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasHistoryStatus))]
    private string _historyStatus = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowStatusArea))]
    private bool _historyStatusIsError;

    public bool HasHistoryStatus => HistoryStatus.Length > 0;

    public bool HasHistoryItems => HistoryItems.Count > 0;

    partial void OnHistorySearchChanged(string value) => ApplyHistoryFilter();

    /// <summary>Loads the list when the flyout opens (never on startup).</summary>
    [RelayCommand]
    private async Task LoadHistoryAsync()
    {
        HistoryStatusIsError = false;
        if (_services.Conversations is not { } repository)
        {
            _history = [];
            ApplyHistoryFilter();
            HistoryStatus = Text.Resolve("agentHistoryNoStore");
            HistoryStatusIsError = true;
            return;
        }

        IsHistoryLoading = true;
        try
        {
            await CleanupExpiredReasoningAsync();
            var result = await repository.ListAsync(null, _lifetime.Token);
            if (!result.Succeeded)
            {
                HistoryStatus = Text.Format("agentHistoryListFailed", SafeCode(result.ErrorCode ?? result.Status.ToString()));
                HistoryStatusIsError = true;
                return;
            }

            _history = AgentChatHistoryListing.CreateRows(result.Value!, Providers);
            ApplyHistoryFilter();
            var perProvider = _history.Count(item => item.Summary.ProviderId == SelectedProvider?.ProviderId);
            HistoryStatus = perProvider >= MaximumStoredConversations
                ? Text.Format("agentHistoryLimit", MaximumStoredConversations)
                : _history.Count == 0 ? Text.Resolve("agentHistoryEmpty") : "";
            HistoryStatusIsError = perProvider >= MaximumStoredConversations;
        }
        catch (OperationCanceledException) when (_lifetime.IsCancellationRequested)
        {
        }
        catch (Exception)
        {
            HistoryStatus = Text.Format("agentHistoryListFailed", "StoreFailed");
            HistoryStatusIsError = true;
        }
        finally
        {
            IsHistoryLoading = false;
        }
    }

    private void ApplyHistoryFilter()
    {
        HistoryItems.Clear();
        var term = HistorySearch.Trim();
        var today = _services.Clock.GetLocalNow().Date;
        foreach (var item in AgentChatHistoryListing.FilterAndGroup(_history, term, today, static key => Text.Resolve(key)))
        {
            item.IsActive = item.Id == ActiveConversation.Id;
            HistoryItems.Add(item);
        }

        OnPropertyChanged(nameof(HasHistoryItems));
    }

    private void RefreshHistoryActiveFlags()
    {
        foreach (var item in HistoryItems)
        {
            item.IsActive = item.Id == ActiveConversation.Id;
        }
    }

    /// <summary>Opens a readable conversation of the history. Unreadable rows cannot be opened.</summary>
    [RelayCommand]
    private Task OpenHistoryItemAsync(AgentHistoryItemViewModel? item)
    {
        if (item is null)
        {
            return Task.CompletedTask;
        }

        if (!item.IsReadable)
        {
            HistoryStatus = Text.Resolve(item.Kind == AgentHistoryItemKind.UnsupportedVersion
                ? "agentHistoryOpenNewerVersion" : "agentHistoryOpenUnreadable");
            HistoryStatusIsError = true;
            return Task.CompletedTask;
        }

        return OpenConversationAsync(item.Id, restoring: false);
    }

    private async Task OpenConversationAsync(Guid id, bool restoring)
    {
        if (_conversations.TryGetValue(id, out var loaded))
        {
            ActivateConversation(loaded);
            return;
        }

        AgentPersistenceResult<AgentConversation> result;
        try
        {
            result = await _services.Conversations!.GetAsync(id, _lifetime.Token);
        }
        catch (OperationCanceledException) when (_lifetime.IsCancellationRequested)
        {
            return;
        }
        catch (Exception)
        {
            result = AgentPersistenceResult.Failure<AgentConversation>(AgentPersistenceStatus.Failed, "StoreFailed");
        }

        if (!result.Succeeded)
        {
            // Restoring a conversation that no longer exists is silent (it was erased); anything else is visible.
            if (restoring && result.Status == AgentPersistenceStatus.NotFound)
            {
                return;
            }

            var message = result.Status switch
            {
                AgentPersistenceStatus.Unreadable => Text.Resolve("agentHistoryOpenUnreadable"),
                AgentPersistenceStatus.UnsupportedVersion => Text.Resolve("agentHistoryOpenNewerVersion"),
                AgentPersistenceStatus.NotFound => Text.Resolve("agentHistoryOpenMissing"),
                _ => Text.Format("agentHistoryOpenFailed", SafeCode(result.ErrorCode ?? result.Status.ToString())),
            };
            HistoryStatus = message;
            HistoryStatusIsError = true;
            if (restoring)
            {
                StatusDetail = message;
                OnPropertyChanged(nameof(StatusText));
            }

            return;
        }

        if (_conversations.TryGetValue(id, out loaded))
        {
            ActivateConversation(loaded); // Opened meanwhile (double click).
            return;
        }

        var conversation = AgentChatConversation.FromRecord(result.Value!,
            proposalId => _services.Proposals is { } store && store.TryGet(proposalId, out var entry) ? entry : null,
            _services.Clock.GetUtcNow());
        foreach (var card in conversation.Items.OfType<AgentEditProposalCardItem>())
        {
            card.ReviewHandler = ReviewProposalAsync;
        }

        _conversations[conversation.Id] = conversation;
        ActivateConversation(conversation);
        if (!restoring)
        {
            ComposerFocusRequested?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>Confirms an inline rename (Enter).</summary>
    [RelayCommand]
    private async Task CommitRenameAsync(AgentHistoryItemViewModel? item)
    {
        if (item is not { IsRenaming: true, IsReadable: true })
        {
            return;
        }

        var title = AgentChatConversation.TitleFrom(item.RenameText);
        item.IsRenaming = false;
        if (title.Length == 0 || title == item.Title)
        {
            return;
        }

        if (_conversations.TryGetValue(item.Id, out var loaded))
        {
            loaded.Title = title;
            item.Title = title;
            await SaveConversationAsync(loaded);
            return;
        }

        var repository = _services.Conversations!;
        try
        {
            var stored = await repository.GetAsync(item.Id, _lifetime.Token);
            if (!stored.Succeeded)
            {
                HistoryStatus = Text.Format("agentHistoryRenameFailed", SafeCode(stored.ErrorCode ?? stored.Status.ToString()));
                HistoryStatusIsError = true;
                return;
            }

            var saved = await repository.SaveAsync(stored.Value! with { Title = title, UpdatedAt = _services.Clock.GetUtcNow() },
                stored.Value!.Revision, _lifetime.Token);
            if (saved.Succeeded)
            {
                item.Title = title;
                return;
            }

            HistoryStatus = saved.Status == AgentPersistenceStatus.Conflict
                ? Text.Resolve("agentHistoryRenameConflict")
                : Text.Format("agentHistoryRenameFailed", SafeCode(saved.ErrorCode ?? saved.Status.ToString()));
            HistoryStatusIsError = true;
        }
        catch (OperationCanceledException) when (_lifetime.IsCancellationRequested)
        {
        }
    }

    /// <summary>Confirmed delete of one conversation (inline confirmation first; unreadable rows included).</summary>
    [RelayCommand]
    private async Task ConfirmDeleteAsync(AgentHistoryItemViewModel? item)
    {
        if (item is not { IsConfirmingDelete: true })
        {
            return;
        }

        item.IsConfirmingDelete = false;
        if (_conversations.TryGetValue(item.Id, out var loaded) && loaded.IsBusy)
        {
            HistoryStatus = Text.Resolve("agentHistoryDeleteBusy");
            HistoryStatusIsError = true;
            return;
        }

        var providerId = loaded?.ProviderId ?? item.Summary.ProviderId;
        try
        {
            if (loaded is not null) await CloseSessionAsync(loaded);
            string? providerSessionId = loaded?.ProviderSessionId;
            if (string.Equals(providerId, AgentProviderIds.GitHubCopilotSubscription, StringComparison.Ordinal) &&
                loaded is null && item.IsReadable && _services.Conversations is { } readableRepository)
            {
                var stored = await readableRepository.GetAsync(item.Id, _lifetime.Token);
                if (!stored.Succeeded || stored.Value is null)
                    throw new InvalidOperationException("CopilotConversationSessionUnavailable");
                providerSessionId = stored.Value.ProviderSessionId;
            }
            else if (string.Equals(providerId, AgentProviderIds.GitHubCopilotSubscription, StringComparison.Ordinal) &&
                     loaded is null && !item.IsReadable)
            {
                throw new InvalidOperationException("CopilotHistoryContainsUnreadableSession");
            }

            if (loaded is not null && string.Equals(providerId, AgentProviderIds.GitHubCopilotSubscription, StringComparison.Ordinal))
                foreach (var volatileId in loaded.VolatileProviderSessionIds.ToArray())
                    await DeleteNativeProviderSessionAsync(AgentProviderIds.GitHubCopilotSubscription, volatileId, _lifetime.Token);
            if (providerSessionId is not null && providerId is not null)
                await DeleteNativeProviderSessionAsync(providerId, providerSessionId, _lifetime.Token);
        }
        catch (OperationCanceledException) when (_lifetime.IsCancellationRequested)
        {
            return;
        }
        catch (Exception exception)
        {
            HistoryStatus = Text.Format("agentHistoryDeleteFailed", SafeCode(exception.Message));
            HistoryStatusIsError = true;
            return;
        }

        AgentPersistenceOutcome outcome;
        try
        {
            // Readable rows are deleted by revision; unreadable/newer ones only by this explicit, unconditional delete.
            outcome = await _services.Conversations!.DeleteAsync(item.Id,
                item.IsReadable ? loaded?.Revision is > 0 ? loaded.Revision : item.Summary.Revision : null, _lifetime.Token);
        }
        catch (OperationCanceledException) when (_lifetime.IsCancellationRequested)
        {
            return;
        }
        catch (Exception)
        {
            outcome = new AgentPersistenceOutcome(AgentPersistenceStatus.Failed, "StoreFailed");
        }

        if (!outcome.Succeeded && outcome.Status != AgentPersistenceStatus.NotFound)
        {
            HistoryStatus = outcome.Status == AgentPersistenceStatus.Conflict
                ? Text.Resolve("agentHistoryDeleteConflict")
                : Text.Format("agentHistoryDeleteFailed", SafeCode(outcome.ErrorCode ?? outcome.Status.ToString()));
            HistoryStatusIsError = true;
            return;
        }

        _services.Proposals?.ForgetConversation(item.Id);
        if (loaded is not null)
        {
            _conversations.Remove(item.Id);
            await CloseSessionAsync(loaded);
            if (ReferenceEquals(loaded, ActiveConversation))
            {
                ActivateConversation(CreateConversation(SelectedProvider?.ProviderId ?? "", SelectedModel));
            }
        }

        _history = [.. _history.Where(existing => existing.Id != item.Id)];
        ApplyHistoryFilter();
        HistoryStatus = Text.Resolve("agentHistoryDeleted");
        HistoryStatusIsError = false;
    }

    /// <summary>Erases persisted and in-flight copies without letting cancelled turns recreate the deleted history.</summary>
    internal async Task<int> EraseProviderHistoryAsync(string providerId)
    {
        var erased = _conversations.Values.Where(c => c.ProviderId == providerId).ToArray();
        foreach (var conversation in erased)
        {
            _erasedConversationIds.TryAdd(conversation.Id, 0);
            if (conversation.Turn is { } turn) await turn.RequestCancellationAsync();
        }

        // Drain saves that began before the erase request. Suppressed turns cannot write again after this point.
        foreach (var conversation in erased)
        {
            await conversation.SaveGate.WaitAsync();
            conversation.SaveGate.Release();
        }

        var erasedCount = await EraseStoredHistoryAsync(_services, providerId, _lifetime.Token, erased, CloseSessionAsync);

        foreach (var conversation in erased)
        {
            _conversations.Remove(conversation.Id);
            _services.Proposals?.ForgetConversation(conversation.Id);
            _ = CloseSessionAsync(conversation);
        }

        if (!_conversations.ContainsKey(ActiveConversation.Id))
            ActivateConversation(CreateConversation(SelectedProvider?.ProviderId ?? "", SelectedModel));

        _history = [.. _history.Where(item => item.Summary.ProviderId != providerId)];
        ApplyHistoryFilter();
        return erasedCount;
    }

    // Preferences can open before the first chat. Preserve native Copilot cleanup in both paths.
    internal static async Task<int> EraseStoredHistoryAsync(Agents.AgentChatServices services, string providerId,
        CancellationToken cancellationToken, AgentChatConversation[]? loaded = null, Func<AgentChatConversation, Task>? closeSession = null)
    {
        var erased = loaded ?? [];
        if (string.Equals(providerId, AgentProviderIds.GitHubCopilotSubscription, StringComparison.Ordinal))
        {
            var providerSessionIds = erased.Select(static conversation => conversation.ProviderSessionId)
                .Where(static id => !string.IsNullOrWhiteSpace(id)).Cast<string>().ToHashSet(StringComparer.Ordinal);
            if (services.Conversations is { } copilotRepository)
            {
                var summaries = await copilotRepository.ListAsync(providerId, cancellationToken);
                if (!summaries.Succeeded || summaries.Value is null)
                    throw new InvalidOperationException("CopilotHistoryReadFailed");
                foreach (var summary in summaries.Value)
                {
                    if (summary.State != AgentConversationSummaryState.Readable)
                        throw new InvalidOperationException("CopilotHistoryContainsUnreadableSession");
                    var loadedConversation = erased.FirstOrDefault(c => c.Id == summary.Id);
                    if (loadedConversation is not null) continue;
                    var stored = await copilotRepository.GetAsync(summary.Id, cancellationToken);
                    if (!stored.Succeeded || stored.Value is null)
                        throw new InvalidOperationException("CopilotHistoryReadFailed");
                    if (!string.IsNullOrWhiteSpace(stored.Value.ProviderSessionId))
                        providerSessionIds.Add(stored.Value.ProviderSessionId);
                }
            }

            if (closeSession is not null)
                foreach (var conversation in erased) await closeSession(conversation);
            foreach (var conversation in erased)
                providerSessionIds.UnionWith(conversation.VolatileProviderSessionIds);
            foreach (var sessionId in providerSessionIds)
                await (services.Runtime ?? throw new InvalidOperationException("ProviderSessionCleanupUnavailable"))
                    .DeleteProviderSessionAsync(providerId, sessionId, cancellationToken);
        }

        var erasedCount = 0;
        if (services.Conversations is { } repository)
        {
            var result = await repository.DeleteAllAsync(providerId, cancellationToken);
            if (!result.Succeeded)
                throw new InvalidOperationException("AgentHistoryEraseFailed:" + SafeCode(result.ErrorCode ?? result.Status.ToString()));
            erasedCount = result.Value;
        }

        return erasedCount;
    }

    private async Task DeleteNativeProviderSessionAsync(string providerId, string providerSessionId, CancellationToken cancellationToken)
    {
        if (_services.Runtime is not { } runtime)
            throw new InvalidOperationException("ProviderSessionCleanupUnavailable");
        await runtime.DeleteProviderSessionAsync(providerId, providerSessionId, cancellationToken);
    }

    // ---- Persistence (IAgentConversationRepository; failures visible, conversation kept in memory). ----

    public string? ActivePersistenceText => IsHistoryDisabled && !ActiveConversation.IsEmpty
        ? Text.Resolve("agentHistoryDisabled")
        : ActiveConversation.PersistenceText;

    public bool HasActivePersistenceText => !string.IsNullOrEmpty(ActivePersistenceText);

    public bool ActivePersistenceIsError => !IsHistoryDisabled && ActiveConversation.PersistenceIsError;

    /// <summary>"Guardar histórico" is off for the selected provider.</summary>
    public bool IsHistoryDisabled => CurrentPermissions is { KeepHistory: false };

    /// <summary>Completion of the latest save of a conversation (for tests); saves of one conversation are serialized.</summary>
    internal Task LastSave { get; private set; } = Task.CompletedTask;

    private Task SaveConversationAsync(AgentChatConversation conversation)
    {
        var task = SaveConversationCoreAsync(conversation);
        LastSave = task;
        return task;
    }

    /// <summary>
    /// With history enabled, Copilot's SDK writes native session files even when its cross-session store is disabled. Reserve the
    /// native ID in the existing conversation repository before the SDK can create a session or receive a prompt.
    /// A failed or unreadable write leaves the turn blocked; the same in-memory ID can be retried safely.
    /// History opt-out uses the provider's volatile store and does not reserve an ID in durable history.
    /// </summary>
    private async Task<bool> ReserveCopilotSessionAsync(AgentChatConversation conversation, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (_services.Conversations is not { } repository || conversation.IsWriteBlocked ||
            _erasedConversationIds.ContainsKey(conversation.Id))
        {
            SetPersistence(conversation, Text.Resolve("agentHistoryNoStore"), isError: true);
            return false;
        }

        conversation.ProviderSessionId ??= Guid.NewGuid().ToString("D");
        var reservedId = conversation.ProviderSessionId;
        await SaveConversationAsync(conversation);
        cancellationToken.ThrowIfCancellationRequested();

        try
        {
            var stored = await repository.GetAsync(conversation.Id, cancellationToken);
            if (stored.Succeeded && string.Equals(stored.Value?.ProviderSessionId, reservedId, StringComparison.Ordinal) &&
                MaySaveHistory(conversation) && !_erasedConversationIds.ContainsKey(conversation.Id))
                return true;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception)
        {
            // The persisted reservation cannot be verified, so no prompt may be sent.
        }

        SetPersistence(conversation, Text.Format("agentPersistenceFailed", "CopilotHistoryReservationFailed"), isError: true);
        return false;
    }

    private async Task SaveConversationCoreAsync(AgentChatConversation conversation)
    {
        if (_disposed || _erasedConversationIds.ContainsKey(conversation.Id) || conversation.IsEmpty ||
            string.IsNullOrWhiteSpace(conversation.ProviderId))
        {
            return;
        }

        if (_services.Conversations is not { } repository)
        {
            SetPersistence(conversation, Text.Resolve("agentHistoryNoStore"), isError: true);
            return;
        }

        if (!MaySaveHistory(conversation))
        {
            return;
        }

        var preference = _reasoningPreferences.GetValueOrDefault(conversation.ProviderId);
        conversation.AllowReasoningPersistence = string.Equals(conversation.ProviderId, LocalAgentProvider.Id, StringComparison.Ordinal) &&
            preference?.Persist == true &&
            _permissions.TryGetValue(conversation.ProviderId, out var permissionSlot) && permissionSlot.Value?.KeepHistory == true;
        if (conversation.AllowReasoningPersistence && preference is { } reasoningPreference)
        {
            foreach (var reasoning in conversation.Items.OfType<AgentReasoningItem>())
            {
                if (reasoning.RetentionExpiresAtUtc is { } expiry &&
                    expiry > MaximumReasoningExpiry(reasoning.Timestamp, reasoningPreference.RetentionDays))
                    reasoning.RetentionExpiresAtUtc = MaximumReasoningExpiry(reasoning.Timestamp, reasoningPreference.RetentionDays);
            }
        }

        if (conversation.IsWriteBlocked)
        {
            return;
        }

        await conversation.SaveGate.WaitAsync();
        try
        {
            // Permission changes can arrive while this save waits behind another save of the same conversation.
            if (_erasedConversationIds.ContainsKey(conversation.Id) || !MaySaveHistory(conversation)) return;
            var result = await repository.SaveAsync(conversation.ToRecord(_services.Clock.GetUtcNow()), conversation.Revision, _lifetime.Token);
            if (result.Status == AgentPersistenceStatus.Conflict)
            {
                // Someone else wrote this conversation: adopt the stored revision and keep this window's rows (the
                // in-memory conversation is the one the user sees), with a visible notice.
                var stored = await repository.GetAsync(conversation.Id, _lifetime.Token);
                if (!MaySaveHistory(conversation)) return;
                if (stored.Succeeded)
                {
                    result = await repository.SaveAsync(conversation.ToRecord(_services.Clock.GetUtcNow()), stored.Value!.Revision, _lifetime.Token);
                    if (result.Succeeded)
                    {
                        Adopt(conversation, result.Value!);
                        SetPersistence(conversation, Text.Resolve("agentPersistenceConflictMerged"), isError: false);
                        return;
                    }
                }
                else if (stored.Status is AgentPersistenceStatus.Unreadable or AgentPersistenceStatus.UnsupportedVersion)
                {
                    result = AgentPersistenceResult.Failure<AgentConversation>(stored.Status, stored.ErrorCode);
                }
            }

            switch (result.Status)
            {
                case AgentPersistenceStatus.Succeeded:
                    var first = conversation.Revision == 0;
                    Adopt(conversation, result.Value!);
                    SetPersistence(conversation, null, isError: false);
                    if (first && ReferenceEquals(conversation, ActiveConversation))
                    {
                        _host.OnPanelPreferencesChanged(); // The active conversation can now be restored.
                    }

                    break;
                case AgentPersistenceStatus.Invalid when result.ErrorCode == "HistoryDisabled":
                    SetPersistence(conversation, null, isError: false);
                    break;
                case AgentPersistenceStatus.Unreadable when result.ErrorCode == "PermissionsUnreadable":
                case AgentPersistenceStatus.UnsupportedVersion when result.ErrorCode == "PermissionsUnsupportedVersion":
                    SetPersistence(conversation, Text.Resolve("agentHistoryPermissionsUnknown"), isError: true);
                    break;
                case AgentPersistenceStatus.Unreadable or AgentPersistenceStatus.UnsupportedVersion:
                    conversation.IsWriteBlocked = true; // Never overwrite a stored copy this version cannot read.
                    SetPersistence(conversation, Text.Resolve("agentPersistenceStoredUnreadable"), isError: true);
                    break;
                case AgentPersistenceStatus.Invalid when result.ErrorCode == "ConversationLimitReached":
                    SetPersistence(conversation, Text.Format("agentPersistenceLimit", MaximumStoredConversations), isError: true);
                    break;
                case AgentPersistenceStatus.Conflict:
                    SetPersistence(conversation, Text.Resolve("agentPersistenceConflict"), isError: true);
                    break;
                default:
                    SetPersistence(conversation, Text.Format("agentPersistenceFailed", SafeCode(result.ErrorCode ?? result.Status.ToString())), isError: true);
                    break;
            }
        }
        catch (OperationCanceledException) when (_lifetime.IsCancellationRequested)
        {
        }
        catch (Exception)
        {
            SetPersistence(conversation, Text.Format("agentPersistenceFailed", "StoreFailed"), isError: true);
        }
        finally
        {
            if (!_disposed)
            {
                conversation.SaveGate.Release();
            }
        }
    }

    private bool MaySaveHistory(AgentChatConversation conversation)
    {
        if (!_permissions.TryGetValue(conversation.ProviderId, out var slot) || slot.Value is not { } permissions)
        {
            if (slot?.Failure is not null || _services.Permissions is null)
            {
                // Without readable permissions the opt-out is unknown: nothing is written (privacy first), visibly.
                SetPersistence(conversation, Text.Resolve("agentHistoryPermissionsUnknown"), isError: true);
            }

            return false; // Still loading: saved when the permissions arrive (OnPermissionsChanged).
        }

        if (!permissions.KeepHistory)
        {
            SetPersistence(conversation, null, isError: false);
            OnPropertyChanged(nameof(ActivePersistenceText));
            OnPropertyChanged(nameof(HasActivePersistenceText));
            return false;
        }

        return true;
    }

    private static void Adopt(AgentChatConversation conversation, AgentConversation stored)
    {
        conversation.Revision = stored.Revision;
        conversation.UpdatedAt = stored.UpdatedAt;
    }

    private static void SetPersistence(AgentChatConversation conversation, string? text, bool isError)
    {
        conversation.PersistenceIsError = isError;
        conversation.PersistenceText = text;
    }

    /// <summary>The provider reported its own session ID (resume after restart); persisted with the conversation.</summary>
    internal static void ReportProviderSessionId(AgentChatConversation conversation, string? providerSessionId)
    {
        if (string.IsNullOrWhiteSpace(providerSessionId) || providerSessionId.Length > 256 || providerSessionId.Any(char.IsControl) ||
            conversation.ProviderSessionId == providerSessionId)
        {
            return;
        }

        conversation.ProviderSessionId = providerSessionId;
    }

    private async Task RunReasoningRetentionCleanupAsync()
    {
        using var timer = new PeriodicTimer(TimeSpan.FromHours(1));
        try
        {
            while (await timer.WaitForNextTickAsync(_lifetime.Token))
                await CleanupExpiredReasoningAsync();
        }
        catch (OperationCanceledException) when (_lifetime.IsCancellationRequested)
        {
        }
    }

    private async Task CleanupExpiredReasoningAsync()
    {
        if (_services.Conversations is not { } repository || _disposed) return;
        var preference = _reasoningPreferences.GetValueOrDefault(LocalAgentProvider.Id);
        try
        {
            var permissionKnown = _permissions.TryGetValue(LocalAgentProvider.Id, out var permissionSlot) && permissionSlot.Value is not null;
            if (!permissionKnown)
            {
                // Unknown permission state must fail closed for writes but must not be mistaken for a user opt-out
                // that deletes already-retained content. Continue expiry-only maintenance using the owner's gate.
                var prune = await repository.PruneExpiredReasoningAsync(_services.Clock.GetUtcNow(), 30, _lifetime.Token);
                if (!prune.Succeeded)
                    SetPersistence(ActiveConversation, Text.Resolve("agentReasoningCleanupFailed"), isError: true);
                return;
            }

            var keepHistory = permissionSlot!.Value!.KeepHistory;
            var enabled = preference?.Persist == true && keepHistory;
            var retentionDays = preference?.RetentionDays ?? 7;
            var policyResult = await repository.SetReasoningRetentionPolicyAsync(enabled, retentionDays, _lifetime.Token);
            if (!policyResult.Succeeded)
            {
                SetPersistence(ActiveConversation, Text.Resolve("agentReasoningCleanupFailed"), isError: true);
                return;
            }
            var result = enabled
                ? await repository.PruneExpiredReasoningAsync(_services.Clock.GetUtcNow(), retentionDays, _lifetime.Token)
                : await repository.PurgeReasoningAsync(LocalAgentProvider.Id, _lifetime.Token);
            if (!result.Succeeded)
            {
                SetPersistence(ActiveConversation, Text.Resolve("agentReasoningCleanupFailed"), isError: true);
                return;
            }

            var now = _services.Clock.GetUtcNow();
            foreach (var reasoning in _conversations.Values.SelectMany(static conversation => conversation.Items)
                         .OfType<AgentReasoningItem>()
                         .Where(item => item.RetentionExpiresAtUtc is { } expiry && expiry <= now).ToArray())
            {
                var conversation = _conversations.Values.FirstOrDefault(candidate => candidate.Items.Contains(reasoning));
                conversation?.Items.Remove(reasoning);
            }
            if (!enabled && permissionKnown)
            {
                foreach (var conversation in _conversations.Values.Where(item =>
                             string.Equals(item.ProviderId, LocalAgentProvider.Id, StringComparison.Ordinal)))
                {
                    if (conversation.Turn is { } turn)
                    {
                        turn.PersistReasoning = false;
                        foreach (var reasoning in turn.Conversation.Items.OfType<AgentReasoningItem>())
                            reasoning.IsRetentionEligible = false;
                    }
                }
            }
            if (ActiveConversation.PersistenceText == Text.Resolve("agentReasoningCleanupFailed"))
                SetPersistence(ActiveConversation, null, isError: false);
        }
        catch (OperationCanceledException) when (_lifetime.IsCancellationRequested)
        {
        }
        catch (Exception)
        {
            SetPersistence(ActiveConversation, Text.Resolve("agentReasoningCleanupFailed"), isError: true);
        }
    }

    private Task PurgeRetainedReasoningAsync() => CleanupExpiredReasoningAsync();

    private static void ReportVolatileProviderSessionId(AgentChatConversation conversation, string providerSessionId)
    {
        if (!string.IsNullOrWhiteSpace(providerSessionId) && providerSessionId.Length <= 128 &&
            !providerSessionId.Any(char.IsControl))
            conversation.VolatileProviderSessionIds.Add(providerSessionId);
    }



    private readonly AgentProposalEditors _proposalEditors = new();

    /// <summary>The target editor tab is active and a hunk review surface can be opened over that editor.</summary>
    public event EventHandler<AgentEditProposalReviewViewModel>? ProposalReviewRequested;
    private async Task<AgentToolConfirmationDecision> OnConfirmationRequestedAsync(
        AgentToolConfirmationRequest request, CancellationToken cancellationToken)
    {
        if (!_conversations.TryGetValue(request.ConversationId, out var conversation) || cancellationToken.IsCancellationRequested)
            return AgentToolConfirmationDecision.Rejected;
        var card = new AgentToolConfirmationCardItem(request, cancellationToken);
        conversation.Items.Add(card);
        if (ReferenceEquals(conversation, ActiveConversation)) ConfirmationShown?.Invoke(this, card);
        return await card.Decision;
    }

    private static void CloseConfirmations(AgentChatConversation conversation)
    {
        foreach (var card in conversation.Items.OfType<AgentToolConfirmationCardItem>().Where(static card => card.IsPending))
            card.Close();
    }

    private void OnProposalAdded(object? sender, AgentEditProposalEntry entry)
    {
        if (!_conversations.TryGetValue(entry.Proposal.ConversationId, out var conversation)) return;
        var card = AgentEditProposalCardItem.From(entry);
        card.ReviewHandler = ReviewProposalAsync;
        card.ApplyAllHandler = ApplyProposalAllAsync;
        card.DiscardHandler = DiscardProposalAsync;
        card.KeepHandler = KeepProposalAsync;
        card.RevertHandler = RevertProposalAsync;
        card.IsAutomatic = entry.Proposal.Handling == AgentProposalHandling.AutoApplyToBuffer;
        conversation.Items.Add(card);
        _ = SaveConversationAsync(conversation);
        if (card.IsAutomatic) _ = ApplyAutomaticProposalAsync(card);
    }

    private void OnProposalUpdated(object? sender, AgentEditProposalEntry entry)
    {
        foreach (var conversation in _conversations.Values)
            if (conversation.Items.OfType<AgentEditProposalCardItem>().FirstOrDefault(card => card.ProposalId == entry.Id) is { } card)
                card.Entry = entry;
    }

    /// <summary>Activates the captured target tab before opening the hunk review.</summary>
    private async Task ReviewProposalAsync(AgentEditProposalCardItem card)
    {
        if (card.TargetPath is null && card.TabId is null || _services.Proposals is not AgentEditProposalStore store) return;
        var editor = await _host.OpenEditorAsync(card.TargetPath, card.TabId);
        if (editor is null) { card.ErrorText = Text.Resolve("agentDiffEditorUnavailable"); return; }
        _proposalEditors.Remember(card.ProposalId, editor);
        store.RequestReview(card.ProposalId);
    }

    private void OnProposalReviewRequested(object? sender, AgentEditProposalEntry entry)
    {
        if (!_proposalEditors.TryTake(entry.Id, out var editor)) return;
        var automatic = entry.Proposal.Handling == AgentProposalHandling.AutoApplyToBuffer;
        ProposalReviewRequested?.Invoke(this, new AgentEditProposalReviewViewModel(entry, editor, _services.Proposals!, automatic));
    }

    private async Task ApplyAutomaticProposalAsync(AgentEditProposalCardItem card)
    {
        if (card.TargetPath is null && card.TabId is null || _services.Proposals is not { } store) return;
        var editor = await _host.OpenEditorAsync(card.TargetPath, card.TabId);
        if (editor is null) { card.ErrorText = Text.Resolve("agentDiffEditorUnavailable"); return; }
        var mutation = store.Mutate(card.ProposalId, current =>
        {
            var outcome = AgentEditProposalApplier.ApplyPending(editor, current, skipRedactionMarkers: true);
            return (outcome, outcome.Succeeded ? outcome.States : null);
        });
        if (mutation is null || !mutation.Result.Succeeded) { card.ErrorText = Text.Resolve("agentDiffEditorUnavailable"); return; }
        var outcome = mutation.Result;
        if (outcome.Stale > 0) card.ErrorText = Text.Resolve("agentDiffSomeStale");
        else if (outcome.Changed > 0) card.ErrorText = Text.Resolve("agentDiffAutoApplied");
    }

    private async Task ApplyProposalAllAsync(AgentEditProposalCardItem card)
    {
        if (_services.Proposals is not { } store || card.TargetPath is null && card.TabId is null) return;
        var editor = await _host.OpenEditorAsync(card.TargetPath, card.TabId);
        if (editor is null) { card.ErrorText = Text.Resolve("agentDiffEditorUnavailable"); return; }
        var mutation = store.Mutate(card.ProposalId, current =>
        {
            var outcome = AgentEditProposalApplier.ApplyPending(editor, current);
            return (outcome, outcome.Succeeded ? outcome.States : null);
        });
        if (mutation is null || !mutation.Result.Succeeded) { card.ErrorText = Text.Resolve("agentDiffEditorUnavailable"); return; }
        var outcome = mutation.Result;
        card.ErrorText = outcome.Stale > 0 ? Text.Resolve("agentDiffSomeStale") : null;
    }

    private async Task DiscardProposalAsync(AgentEditProposalCardItem card)
    {
        if (_services.Proposals is not { } store || !store.TryGet(card.ProposalId, out var current)) return;
        if (!current.HasApplied)
        {
            store.Mutate(card.ProposalId, entry => (true, AgentEditProposalApplier.DiscardPending(entry)));
            return;
        }
        if (card.TargetPath is null && card.TabId is null) return;
        var editor = await _host.OpenEditorAsync(card.TargetPath, card.TabId);
        if (editor is null) { card.ErrorText = Text.Resolve("agentDiffEditorUnavailable"); return; }
        var mutation = store.Mutate(card.ProposalId, entry =>
        {
            var outcome = entry.HasApplied
                ? AgentEditProposalApplier.RevertApplied(editor, entry, AgentEditHunkState.Discarded)
                : new AgentEditApplyOutcome(true, AgentEditProposalApplier.DiscardPending(entry), 0, 0);
            return (outcome, outcome.Succeeded ? outcome.States : null);
        });
        if (mutation is null || !mutation.Result.Succeeded) card.ErrorText = Text.Resolve("agentDiffEditorUnavailable");
    }

    private Task KeepProposalAsync(AgentEditProposalCardItem card)
    {
        _services.Proposals?.Mutate(card.ProposalId, entry => (true, AgentEditProposalApplier.KeepApplied(entry)));
        return Task.CompletedTask;
    }

    private async Task RevertProposalAsync(AgentEditProposalCardItem card)
    {
        if (_services.Proposals is not { } store || card.TargetPath is null && card.TabId is null) return;
        var editor = await _host.OpenEditorAsync(card.TargetPath, card.TabId);
        if (editor is null) { card.ErrorText = Text.Resolve("agentDiffEditorUnavailable"); return; }
        var mutation = store.Mutate(card.ProposalId, entry =>
        {
            var outcome = AgentEditProposalApplier.RevertApplied(editor, entry, AgentEditHunkState.Reverted);
            return (outcome, outcome.Succeeded ? outcome.States : null);
        });
        if (mutation is null || !mutation.Result.Succeeded) card.ErrorText = Text.Resolve("agentDiffEditorUnavailable");
    }

}
