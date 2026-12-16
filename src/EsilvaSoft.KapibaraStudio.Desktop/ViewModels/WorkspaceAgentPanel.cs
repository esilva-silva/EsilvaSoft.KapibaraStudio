using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Desktop.Agents;

namespace EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

/// <summary>Workspace-global agent panel; tab changes update captured context without replacing its conversation.</summary>
internal sealed class WorkspaceAgentPanel(WorkspaceViewModel host, AgentChatServicesFactory? servicesFactory, Action scheduleSave) : IAsyncDisposable
{
    private AgentChatViewModel? _agentChat;
    internal AgentPanelPreferences? Preferences { get; private set; }
    internal bool IsRestoring { get; private set; }

    internal void Restore(WorkspacePreferences preferences)
    {
        Preferences = preferences.AgentPanel;
        if (Preferences is { } saved)
        {
            try { saved.Validate(); IsRestoring = true; host.IsAgentPanelOpen = saved.IsOpen ?? false; }
            catch (InvalidDataException) { Preferences = null; host.IsAgentPanelOpen = false; }
        }
        IsRestoring = false;
        // Restore only the saved provider when it has a declared non-interactive startup account check. This works
        // while the panel remains collapsed and never guesses a default provider or scans the whole catalog.
        if (Preferences?.SelectedProviderId is { } selectedProviderId)
        {
            _ = servicesFactory?.InitializeSavedProviderAsync(selectedProviderId);
        }
    }

    internal void Resize(double width)
    {
        if (WorkspaceLayoutState.ResizePanel(Preferences, width) is not { } updated) return;
        Preferences = updated;
        scheduleSave();
    }

    internal AgentSettingsViewModel CreateProviderSettings()
    {
        if (_agentChat is not null) return _agentChat.CreateSettingsViewModel();
        var services = servicesFactory?.GetServices() ?? AgentChatServices.Unavailable;
        return new(services.Catalog, services.Credentials, Preferences?.SelectedProviderId,
            services.AccountManager, services.CliAccountPresentation, services.Availability,
            () => host.WorkspaceFolder, services.CopilotCliConfiguration, host.SaveCopilotCliExecutablePathAsync);
    }

    internal AgentPermissionsViewModel CreateProviderPermissions(AgentProviderOption provider)
    {
        var services = servicesFactory?.GetServices() ?? AgentChatServices.Unavailable;
        return new(services.Permissions, services.Conversations, provider.ProviderId, provider.Presentation.DisplayName,
            host.WorkspaceFolder, host.ListConnections(), services.McpChannels?.ProductToolsAvailable == true ||
            provider.Presentation.SupportsToolCalling, services.Clock,
            hasWorkspaceFolder: AgentWorkspacePaths.TryGetWorkspaceRoot(host.WorkspaceFolder, out _, services.PathProbe))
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

    internal AgentChatViewModel EnsureAgentChat()
    {
        if (_agentChat is not null)
        {
            _agentChat.ReloadProvidersIfChanged();
            return _agentChat;
        }

        var services = servicesFactory?.GetServices() ?? AgentChatServices.Unavailable;
        _agentChat = new AgentChatViewModel(services, host, Preferences, host.AutocompletePreferences);
        return _agentChat;
    }

    internal void OnWorkspaceContextChanged() => _agentChat?.OnWorkspaceContextChanged();
    internal void RefreshReadScope() => _agentChat?.RefreshReadScope();

    internal void OnPanelPreferencesChanged()
    {
        if (IsRestoring) return;
        Preferences = (_agentChat?.CapturePreferences() ?? Preferences ?? new AgentPanelPreferences()) with
        {
            IsOpen = host.IsAgentPanelOpen,
            // The chat captures provider/model/conversation only; the width is recorded by the host window.
            PanelWidth = Preferences?.PanelWidth,
        };
        scheduleSave();
    }

    public async ValueTask DisposeAsync()
    {
        if (_agentChat is not { } chat) return;
        _agentChat = null;
        try { await chat.DisposeAsync(); } catch { /* Runtime cleanup is best effort on workspace close. */ }
    }
}
