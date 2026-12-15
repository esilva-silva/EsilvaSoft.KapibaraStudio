using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

internal sealed class WorkspaceTabOperations(
    WorkspaceViewModel workspace,
    WorkspaceExplorerConnections explorer,
    Action scheduleSave,
    EventHandler<ResultViewMode> resultViewChosen)
{
    private readonly WorkspacePipelineInputSchemas _schemas = new(workspace.Metadata);

    internal WorkspaceTabViewModel OpenScript(ExplorerNodeViewModel node, ExplorerScriptOperation operation)
    {
        var database = string.IsNullOrWhiteSpace(node.Database) ? node.Profile.DefaultDatabase ?? "admin" : node.Database;
        var tab = CreateTab();
        tab.Restore(new WorkspaceDraft { ProfileId = node.Profile.Id, Database = database, Collection = node.Collection ?? "", Mode = "Console", HistoryEnabled = true,
            Text = ExplorerScripts.Create(operation, database, node.Collection, node.Index, workspace.CaptureUuidPolicy().ResolveOptions(node.Profile.Id)), IsDirty = true }, node.Profile);
        tab.IsConnected = workspace.IsProfileConnected(node.Profile);
        Register(tab); workspace.ActiveTab = tab; scheduleSave();
        return tab;
    }

    internal async Task OpenScriptHistoryAsync(ScriptHistoryEntry entry)
    {
        workspace.NewTabCommand.Execute(null);
        var tab = workspace.ActiveTab!;
        await tab.OpenAsync(entry.Path);
        if (entry.InputJson is not null)
            tab.Restore(tab.Snapshot() with { Mode = "Script", InputJson = entry.InputJson }, tab.Profile);
        scheduleSave();
    }

    internal void OpenConsoleHistory(ConsoleHistoryEntry entry)
    {
        var root = workspace.Roots.FirstOrDefault(r => r.Profile.Id == entry.ProfileId);
        var tab = CreateTab();
        tab.Restore(new WorkspaceDraft { ProfileId = entry.ProfileId, TargetHost = entry.TargetHost, Database = entry.Database, Collection = entry.Collection, Mode = entry.Mode, Limit = entry.DocumentLimit, Text = entry.Script, HistoryEnabled = true }, root?.Profile is { } profile ? profile with { TargetHost = entry.TargetHost } : null);
        tab.IsConnected = tab.Profile is not null && workspace.IsProfileConnected(tab.Profile);
        tab.Messages = workspace.Localization.Format("historyEnvironment", entry.Environment);
        Register(tab); workspace.ActiveTab = tab; scheduleSave();
    }

    internal void OpenDocumentInEditor(WorkspaceTabViewModel source, string json)
    {
        var result = source.IsConsole ? source.SelectedConsoleResult : null;
        var profile = result?.SourceProfile ?? source.Profile;
        if (profile is null) return;
        var database = result?.Database ?? source.Database;
        var collection = result?.Collection ?? source.Collection;
        var node = new ExplorerNodeViewModel(workspace.Workspace, profile, collection, database, collection);
        var tab = OpenScript(node, ExplorerScriptOperation.Shell);
        tab.ContainsResultData = true;
        tab.Messages = workspace.Localization.Resolve("editorDocumentRecoveryOff");
        tab.Text = "// " + workspace.Localization.Resolve("documentEditorIntro") + "\nconst document = EJSON.parse(" + System.Text.Json.JsonSerializer.Serialize(json) + ");\ndocument;\n";
    }

    internal void NewTab()
    {
        var node = workspace.SelectedNode;
        var tab = CreateTab();
        tab.Restore(new WorkspaceDraft { ProfileId = node?.Profile.Id, Database = node?.Database ?? "", Text = "// " + workspace.Localization.Resolve("consoleDraftText") + "\n", Mode = "Console", HistoryEnabled = true }, node?.Profile);
        tab.IsConnected = node is not null && workspace.IsProfileConnected(node.Profile);
        Register(tab); workspace.ActiveTab = tab; scheduleSave();
    }

    internal void OpenCollection(ExplorerNodeViewModel node)
    {
        if (!node.IsCollection) return;
        var tab = CreateTab();
        tab.Restore(new WorkspaceDraft { ProfileId = node.Profile.Id, Database = node.Database, Collection = node.Collection!, Mode = "Console", HistoryEnabled = true, Text = ConsoleScripts.Find(node.Collection!) }, node.Profile);
        tab.IsConnected = workspace.IsProfileConnected(node.Profile);
        Register(tab); workspace.ActiveTab = tab; scheduleSave();
    }

    internal void RemoveTab(WorkspaceTabViewModel tab)
    {
        if (tab.IsRunning) throw new InvalidOperationException(workspace.Localization.Resolve("waitOperationClose"));
        tab.DraftChanged -= OnDraftChanged;
        tab.ResultViewChosen -= resultViewChosen;
        workspace.Tabs.Remove(tab);
        if (workspace.ActiveTab == tab) workspace.ActiveTab = workspace.Tabs.LastOrDefault();
        tab.Dispose();
        scheduleSave();
    }

    internal void Register(WorkspaceTabViewModel tab)
    {
        tab.KnownSyntaxNamespaces = explorer.KnownSyntaxNamespaces;
        tab.Autocomplete = workspace.AutocompleteService;
        tab.TraditionalCompletion = workspace.TraditionalCompletion;
        tab.InlinePreemptiveCompletion = workspace.InlinePreemptiveCompletion;
        tab.AiCompletion = workspace.AiCompletion;
        tab.PipelineInputSchema = _schemas.Resolve;
        tab.CompletionUsage = workspace.CompletionUsage;
        tab.Commands = workspace.Commands;
        tab.Shortcuts = workspace.KeyBindings;
        tab.KnownAutocompleteNames = () => explorer.KnownAutocompleteNames(tab);
        tab.UuidPolicy = workspace.CaptureUuidPolicy(); workspace.Tabs.Add(tab); tab.DraftChanged += OnDraftChanged;
        tab.ResultViewChosen += resultViewChosen;
    }

    internal WorkspaceTabViewModel CreateTab() => new(workspace.Workspace) { CodeFontSize = workspace.CodeFontSize, ResultView = workspace.ResultView };

    private void OnDraftChanged(object? sender, EventArgs e) => scheduleSave();

    internal void DisposeTabs()
    {
        foreach (var tab in workspace.Tabs)
        {
            tab.DraftChanged -= OnDraftChanged;
            tab.ResultViewChosen -= resultViewChosen;
            tab.CancelCommand.Execute(null);
            tab.Dispose();
        }
    }
}
