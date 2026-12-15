using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Desktop.Agents;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Threading;

namespace EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

internal sealed class WorkspaceAgentEditors(
    IList<WorkspaceTabViewModel> tabs,
    IAgentWorkspacePathProbe? paths,
    Func<string, Task<WorkspaceTabViewModel>> openTextFile,
    Action<WorkspaceTabViewModel> activate)
{
    internal static AgentWorkspaceContext Capture(WorkspaceTabViewModel? tab, string? root)
    {
        var path = tab?.FilePath;
        var context = new AgentWorkspaceContext(DateTimeOffset.UtcNow,
            root,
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

    internal string? ResolveAgentProposalText(string? path, string? tabId)
    {
        var tab = tabs.FirstOrDefault(candidate => tabId is not null
            ? string.Equals(candidate.Id.ToString("N"), tabId, StringComparison.OrdinalIgnoreCase) &&
              (path is null || string.Equals(candidate.FilePath, path, WorkspaceFileOperations.FilePathComparison))
            : path is not null && string.Equals(candidate.FilePath, path, WorkspaceFileOperations.FilePathComparison));
        return tab?.Text;
    }

    internal async Task<IAgentBufferEditor?> OpenEditorAsync(string? targetPath, string? tabId)
    {
        if (tabId is { Length: 0 } || targetPath is null && string.IsNullOrWhiteSpace(tabId)) return null;
        if (targetPath is not null && (string.IsNullOrWhiteSpace(targetPath) || paths?.FileExists(targetPath) != true)) return null;
        var pathComparison = WorkspaceFileOperations.FilePathComparison;
        var tab = targetPath is null
            ? tabs.FirstOrDefault(candidate => string.Equals(candidate.Id.ToString("N"), tabId, StringComparison.OrdinalIgnoreCase))
            : tabId is null
            ? tabs.FirstOrDefault(candidate => string.Equals(candidate.FilePath, targetPath, pathComparison))
            : tabs.FirstOrDefault(candidate =>
                string.Equals(candidate.Id.ToString("N"), tabId, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(candidate.FilePath, targetPath, pathComparison));
        if (tab is null && tabId is not null) return null;
        if (tab is null) tab = await openTextFile(targetPath!);
        if (tab is null || !tabs.Contains(tab)) return null;
        activate(tab);

        var desktop = Avalonia.Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime;
        if (desktop?.MainWindow is MainWindow mainWindow) mainWindow.FocusEditorForAgent(tab);
        for (var attempt = 0; attempt < 40; attempt++)
        {
            if (!tabs.Contains(tab) || targetPath is not null && !string.Equals(tab.FilePath, targetPath, pathComparison)) return null;
            var editor = await Dispatcher.UIThread.InvokeAsync(() => tab.EditorBufferProvider?.Invoke());
            if (editor is not null && tabs.Contains(tab) &&
                (targetPath is null || string.Equals(tab.FilePath, targetPath, pathComparison))) return editor;
            await Task.Delay(25);
        }
        return null;
    }
}
