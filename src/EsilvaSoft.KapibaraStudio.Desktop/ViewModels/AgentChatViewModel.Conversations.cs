using System.Collections.ObjectModel;
using System.Collections.Concurrent;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

public sealed partial class AgentChatViewModel
{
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
            _attachments.Add(new Unsubscriber(() =>
            {
                proposals.ProposalAdded -= OnProposalAdded;
                proposals.ProposalUpdated -= OnProposalUpdated;
                proposals.ReviewRequested -= OnProposalReviewRequested;
            }));
        }

        if (_services.Availability is { } availability)
        {
            availability.Changed += OnAvailabilityChanged;
            _attachments.Add(new Unsubscriber(() => availability.Changed -= OnAvailabilityChanged));
        }
    }

    private sealed class Unsubscriber(Action dispose) : IDisposable
    {
        public void Dispose() => dispose();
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

            var names = Providers.ToDictionary(static p => p.ProviderId, static p => p.Presentation.DisplayName, StringComparer.Ordinal);
            _history = [.. result.Value!.Select(summary => new AgentHistoryItemViewModel(summary,
                summary.ProviderId is { } id && names.TryGetValue(id, out var name) ? name : summary.ProviderId))];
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
        string? lastGroup = null;
        var today = _services.Clock.GetLocalNow().Date;
        foreach (var item in _history.Where(item => term.Length == 0 ||
                     item.DisplayTitle.Contains(term, StringComparison.CurrentCultureIgnoreCase)))
        {
            var date = item.Summary.UpdatedAt?.ToLocalTime().Date;
            item.DateGroup = date is not { } day ? Text.Resolve("agentHistoryNoDate")
                : day == today ? Text.Resolve("agentHistoryToday")
                : day == today.AddDays(-1) ? Text.Resolve("agentHistoryYesterday")
                : day.ToString("d", CultureInfo.CurrentCulture);
            item.ShowsDateGroup = item.DateGroup != lastGroup;
            lastGroup = item.DateGroup;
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
}
