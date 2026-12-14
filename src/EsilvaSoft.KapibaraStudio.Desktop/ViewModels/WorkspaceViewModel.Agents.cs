using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Desktop.Agents;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Threading;

namespace EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

/// <summary>Workspace-global agent panel; tab changes update captured context without replacing its conversation.</summary>
public sealed partial class WorkspaceViewModel : IAgentChatHost
{
    private readonly AgentChatServicesFactory? _agentChatServices;
    private readonly IAgentWorkspacePathProbe? _agentPaths;
    private readonly IDisposable? _agentWorkspaceContextAttachment;
    private readonly IDisposable? _agentProposalTextAttachment;
    private AgentChatViewModel? _agentChat;
    private AgentPanelPreferences? _agentPanelPreferences;
    private string? _copilotCliExecutablePath;
    private readonly SemaphoreSlim _copilotCliSaveGate = new(1, 1);
    private bool _restoringAgentPanel;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ActiveAgentChat))]
    private bool _isAgentPanelOpen;

    public AgentChatViewModel? ActiveAgentChat => IsAgentPanelOpen ? EnsureAgentChat() : null;

    public bool IsAgentPlatformComposed => _agentChatServices is not null;

    [RelayCommand]
    private void ToggleAgentPanel() => IsAgentPanelOpen = !IsAgentPanelOpen;

    public void InitializeAgentPanel(WorkspacePreferences preferences)
    {
        _copilotCliExecutablePath = preferences.CopilotCliExecutablePath;
        if (_agentChatServices?.CopilotCliConfiguration is { } cliConfiguration)
            cliConfiguration.ExecutablePath = _copilotCliExecutablePath;
        _agentPanelPreferences = preferences.AgentPanel;
        if (_agentPanelPreferences is { } saved)
        {
            try { saved.Validate(); _restoringAgentPanel = true; IsAgentPanelOpen = saved.IsOpen ?? false; }
            catch (InvalidDataException) { _agentPanelPreferences = null; IsAgentPanelOpen = false; }
        }
        _restoringAgentPanel = false;
        // Restore only the saved provider when it has a declared non-interactive startup account check. This works
        // while the panel remains collapsed and never guesses a default provider or scans the whole catalog.
        if (_agentPanelPreferences?.SelectedProviderId is { } selectedProviderId)
        {
            _ = _agentChatServices?.InitializeSavedProviderAsync(selectedProviderId);
        }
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
        if (value) EnsureAgentChat();
        OnPropertyChanged(nameof(ActiveAgentChat));
        OnPanelPreferencesChanged();
    }

    internal AgentSettingsViewModel CreateProviderSettings()
    {
        if (_agentChat is not null) return _agentChat.CreateSettingsViewModel();
        var services = _agentChatServices?.GetServices() ?? AgentChatServices.Unavailable;
        return new(services.Catalog, services.Credentials, _agentPanelPreferences?.SelectedProviderId,
            services.AccountManager, services.CliAccountPresentation, services.Availability,
            () => WorkspaceFolder, services.CopilotCliConfiguration, SaveCopilotCliExecutablePathAsync);
    }

    internal AgentPermissionsViewModel CreateProviderPermissions(AgentProviderOption provider)
    {
        var services = _agentChatServices?.GetServices() ?? AgentChatServices.Unavailable;
        return new(services.Permissions, services.Conversations, provider.ProviderId, provider.Presentation.DisplayName,
            WorkspaceFolder, ListConnections(), services.McpChannels?.ProductToolsAvailable == true ||
            provider.Presentation.SupportsToolCalling, services.Clock)
        {
            Saved = stored => _agentChat?.OnPermissionsSaved(stored),
            EraseHistory = id => _agentChat is { } chat
                ? chat.EraseProviderHistoryAsync(id)
                : AgentChatViewModel.EraseStoredHistoryAsync(services, id, CancellationToken.None)
        };
    }

    internal void RefreshProviderSettings()
    {
        _agentChat?.ReloadProvidersIfChanged();
        if (_agentChat is { } chat) _ = chat.RefreshLocalModelsAsync();
    }

    private AgentChatViewModel EnsureAgentChat()
    {
        if (_agentChat is not null)
        {
            _agentChat.ReloadProvidersIfChanged();
            return _agentChat;
        }

        var services = _agentChatServices?.GetServices() ?? AgentChatServices.Unavailable;
        _agentChat = new AgentChatViewModel(services, this, _agentPanelPreferences, AutocompletePreferences);
        return _agentChat;
    }

    private void OnActiveTabChangedForAgent(WorkspaceTabViewModel? tab)
    {
        _agentChat?.OnWorkspaceContextChanged();
        OnPropertyChanged(nameof(ActiveAgentChat));
    }

    private void RefreshAgentReadScopes() => _agentChat?.RefreshReadScope();

    public AgentWorkspaceContext CaptureWorkspace()
    {
        var tab = ActiveTab;
        var path = tab?.FilePath;
        var context = new AgentWorkspaceContext(DateTimeOffset.UtcNow,
            WorkspaceRootPath,
            path,
            path is null ? tab?.Title.TrimEnd(' ', '•') : Path.GetFileName(path),
            tab?.Id.ToString("N"),
            tab?.EditorRevision,
            tab?.Text,
            tab?.Profile?.Id.ToString("D"),
            tab?.Profile?.Name,
            string.IsNullOrWhiteSpace(tab?.Database) ? null : tab!.Database,
            tab is { IsConsole: false } && !string.IsNullOrWhiteSpace(tab.Collection) ? tab.Collection : null)
        {
            QueryExecution = tab?.LastAgentQueryExecution
        };
        return context;
    }

    private string? ResolveAgentProposalText(string? path, string? tabId)
    {
        var tab = Tabs.FirstOrDefault(candidate => tabId is not null
            ? string.Equals(candidate.Id.ToString("N"), tabId, StringComparison.OrdinalIgnoreCase) &&
              (path is null || string.Equals(candidate.FilePath, path, FilePathComparison))
            : path is not null && string.Equals(candidate.FilePath, path, FilePathComparison));
        return tab?.Text;
    }

    public string? WorkspaceFolder => WorkspaceRootPath;

    public IReadOnlyList<AgentConnectionChoice> ListConnections() =>
        Profiles.Select(static profile => new AgentConnectionChoice(profile.Id, profile.Name)).ToArray();

    public async Task<IAgentBufferEditor?> OpenEditorAsync(string? targetPath, string? tabId)
    {
        if (tabId is { Length: 0 } || targetPath is null && string.IsNullOrWhiteSpace(tabId)) return null;
        if (targetPath is not null && (string.IsNullOrWhiteSpace(targetPath) || _agentPaths?.FileExists(targetPath) != true)) return null;
        var pathComparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        var tab = targetPath is null
            ? Tabs.FirstOrDefault(candidate => string.Equals(candidate.Id.ToString("N"), tabId, StringComparison.OrdinalIgnoreCase))
            : tabId is null
            ? Tabs.FirstOrDefault(candidate => string.Equals(candidate.FilePath, targetPath, pathComparison))
            : Tabs.FirstOrDefault(candidate =>
                string.Equals(candidate.Id.ToString("N"), tabId, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(candidate.FilePath, targetPath, pathComparison));
        if (tab is null && tabId is not null) return null;
        if (tab is null) tab = await OpenTextFileAsync(targetPath!);
        if (tab is null || !Tabs.Contains(tab)) return null;
        ActiveTab = tab;

        var desktop = Avalonia.Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime;
        if (desktop?.MainWindow is MainWindow mainWindow) mainWindow.FocusEditorForAgent(tab);
        for (var attempt = 0; attempt < 40; attempt++)
        {
            if (!Tabs.Contains(tab) || targetPath is not null && !string.Equals(tab.FilePath, targetPath, pathComparison)) return null;
            var editor = await Dispatcher.UIThread.InvokeAsync(() => tab.EditorBufferProvider?.Invoke());
            if (editor is not null && Tabs.Contains(tab) &&
                (targetPath is null || string.Equals(tab.FilePath, targetPath, pathComparison))) return editor;
            await Task.Delay(25);
        }
        return null;
    }

    public void OnPanelPreferencesChanged()
    {
        if (_restoringAgentPanel) return;
        _agentPanelPreferences = (_agentChat?.CapturePreferences() ?? _agentPanelPreferences ?? new AgentPanelPreferences()) with
        {
            IsOpen = IsAgentPanelOpen,
            // The chat captures provider/model/conversation only; the width is recorded by the host window.
            PanelWidth = _agentPanelPreferences?.PanelWidth,
        };
        ScheduleSave();
    }

    private async Task DisposeAgentChatAsync()
    {
        if (_agentChat is not { } chat) return;
        _agentChat = null;
        try { await chat.DisposeAsync(); } catch { /* Runtime cleanup is best effort on workspace close. */ }
    }

    private static void ReleaseAgentChat(WorkspaceTabViewModel tab) { }
}
