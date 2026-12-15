using System.Collections.ObjectModel;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

internal sealed class WorkspaceTabHistory(WorkspaceService workspace)
{
    internal ObservableCollection<QueryHistoryEntry> History { get; } = [];
    internal ObservableCollection<SavedQuery> SavedQueries { get; } = [];
    internal ObservableCollection<ScriptHistoryEntry> ScriptHistory { get; } = [];
    internal ObservableCollection<ConsoleHistoryEntry> ConsoleHistory { get; } = [];
    internal ObservableCollection<LocalizedConsoleHistoryItem> LocalizedConsoleHistory { get; } = [];

    internal async Task LoadAsync(ConnectionProfile? profile, Func<bool> isCurrent,
        Func<bool> historyEnabled, Func<bool> scriptHistoryEnabled)
    {
        History.Clear();
        SavedQueries.Clear();
        ScriptHistory.Clear();
        ConsoleHistory.Clear();
        LocalizedConsoleHistory.Clear();
        var consoleEntries = await workspace.GetConsoleHistoryAsync();
        if (!isCurrent()) return;
        foreach (var entry in consoleEntries)
        {
            ConsoleHistory.Add(entry);
            LocalizedConsoleHistory.Add(new(entry));
        }
        if (profile is not null)
        {
            var history = historyEnabled() ? await workspace.GetRecentQueryHistoryAsync(profile.Id) : [];
            var saved = await workspace.GetSavedQueriesAsync(profile.Id);
            if (!isCurrent()) return;
            foreach (var entry in history) History.Add(entry);
            foreach (var entry in saved) SavedQueries.Add(entry);
        }
        var scripts = scriptHistoryEnabled() ? await workspace.GetRecentScriptHistoryAsync() : [];
        if (!isCurrent()) return;
        foreach (var entry in scripts) ScriptHistory.Add(entry);
    }
}
