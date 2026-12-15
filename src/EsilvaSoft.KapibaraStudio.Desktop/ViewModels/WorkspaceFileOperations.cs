namespace EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

internal sealed class WorkspaceFileOperations(
    WorkspaceViewModel workspace,
    Func<WorkspaceTabViewModel> createTab,
    Action<WorkspaceTabViewModel> register,
    Action<string?, string?> setStatus,
    Action scheduleSave,
    Func<bool> isDisposed) : IDisposable
{
    private CancellationTokenSource _workspaceEnumeration = new();
    private readonly SemaphoreSlim _workspaceMutation = new(1, 1);
    private readonly SemaphoreSlim _openTextFile = new(1, 1);
    internal static StringComparison FilePathComparison => OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;

    private void CancelWorkspaceEnumeration()
    {
        _workspaceEnumeration.Cancel(); _workspaceEnumeration.Dispose(); _workspaceEnumeration = new();
    }
    public void Dispose()
    {
        CancelWorkspaceEnumeration();
        _workspaceMutation.Dispose();
        _openTextFile.Dispose();
    }
    internal async Task SetWorkspaceFolderAsync(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        if (!Path.IsPathFullyQualified(path)) throw new ArgumentException("A pasta do workspace precisa ter caminho absoluto.", nameof(path));
        var root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
        if (workspace.WorkspaceFileService is null) throw new InvalidOperationException("Serviço de arquivos indisponível.");
        CancelWorkspaceEnumeration(); workspace.WorkspaceRootPath = root; workspace.WorkspaceFiles.Clear(); workspace.SelectedWorkspaceFile = null; workspace.SelectedSidebar = "Files";
        var node = CreateWorkspaceNode(root, root, true);
        workspace.WorkspaceFiles.Add(node);
        var load = LoadChildrenAsync(node);
        node.IsExpanded = true;
        await load; scheduleSave();
    }
    private WorkspaceFileNodeViewModel CreateWorkspaceNode(string path, string root, bool directory) => new(path, root, directory, ExpandWorkspaceNodeAsync);
    internal async Task RefreshWorkspaceFolderAsync()
    {
        if (workspace.WorkspaceFiles.FirstOrDefault() is not { } root) return;
        var node = workspace.SelectedWorkspaceFile is { IsDirectory: true, IsPlaceholder: false } selected ? selected : root;
        await LoadChildrenAsync(node);
    }
    private async Task LoadChildrenAsync(WorkspaceFileNodeViewModel node)
    {
        if (workspace.WorkspaceFileService is null || node.IsPlaceholder || !node.IsDirectory || !string.Equals(node.WorkspaceRoot, workspace.WorkspaceRootPath, FilePathComparison)) return;
        var token = _workspaceEnumeration.Token;
        var request = ++node.LoadVersion;
        node.IsLoading = true; node.Status = workspace.Localization.Resolve("loading"); setStatus("workspaceLoadingFolder", node.Name);
        try
        {
            var relative = Path.GetRelativePath(node.WorkspaceRoot, node.FullPath);
            var entries = await workspace.WorkspaceFileService.ListAsync(node.WorkspaceRoot, relative == "." ? null : relative, token);
            if (token.IsCancellationRequested || request != node.LoadVersion || isDisposed()) return;
            node.ReplaceChildren(entries.Select(e => CreateWorkspaceNode(e.FullPath, node.WorkspaceRoot, e.IsDirectory)));
            node.Status = entries.Count == 0 ? workspace.Localization.Resolve("workspaceEmptyFolder") : "";
            setStatus(entries.Count == 0 ? "workspaceEmptyFolderPath" : null, node.FullPath);
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
        catch (Exception ex)
        {
            if (token.IsCancellationRequested || request != node.LoadVersion || isDisposed()) return;
            var detail = DesktopOperationErrorMessages.Describe(ex);
            node.Status = workspace.Localization.Format("workspaceFolderLoadFailed", detail);
            setStatus("workspaceFolderLoadFailed", detail);
        }
        finally { if (request == node.LoadVersion) node.IsLoading = false; }
    }
    internal Task ExpandWorkspaceNodeAsync(WorkspaceFileNodeViewModel node) => node.IsLoading || node.IsLoaded ? Task.CompletedTask : LoadChildrenAsync(node);
    internal void CloseWorkspaceFolder()
    {
        CancelWorkspaceEnumeration(); workspace.WorkspaceRootPath = null; workspace.WorkspaceFiles.Clear(); workspace.SelectedWorkspaceFile = null;
        setStatus("workspaceNoFolder", null); scheduleSave();
    }
    internal async Task<WorkspaceTabViewModel> OpenTextFileAsync(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        if (!Path.IsPathFullyQualified(path)) throw new ArgumentException("O arquivo precisa ter caminho absoluto.", nameof(path));
        var fullPath = Path.GetFullPath(path);
        await _openTextFile.WaitAsync();
        try
        {
            var existing = workspace.Tabs.FirstOrDefault(t => string.Equals(t.FilePath, fullPath, FilePathComparison));
            if (existing is not null) { workspace.ActiveTab = existing; return existing; }
            var tab = createTab();
            tab.Restore(new Core.WorkspaceDraft { Mode = "Texto", Text = "", IsDirty = false }, null);
            try { await tab.OpenAsync(fullPath); } catch { tab.Dispose(); throw; }
            if (isDisposed()) { tab.Dispose(); throw new ObjectDisposedException(nameof(WorkspaceViewModel)); }
            register(tab); workspace.ActiveTab = tab; scheduleSave(); return tab;
        }
        finally { _openTextFile.Release(); }
    }
    internal void CreateUntitledTextFile()
    {
        var tab = createTab(); tab.Restore(new Core.WorkspaceDraft { Mode = "Texto", Text = "", IsDirty = true }, null);
        register(tab); workspace.ActiveTab = tab;
    }
    internal bool IsInsideWorkspace(string path)
    {
        if (workspace.WorkspaceRootPath is null || !Path.IsPathFullyQualified(path)) return false;
        var root = Path.TrimEndingDirectorySeparator(workspace.WorkspaceRootPath);
        var full = Path.GetFullPath(path);
        var prefix = Path.EndsInDirectorySeparator(root) ? root : root + Path.DirectorySeparatorChar;
        return !string.Equals(root, full, FilePathComparison) && full.StartsWith(prefix, FilePathComparison);
    }
    internal async Task CreateWorkspaceEntryAsync(string name, bool directory, WorkspaceFileNodeViewModel? selected)
    {
        if (workspace.WorkspaceRootPath is not { } root || workspace.WorkspaceFileService is null) return;
        ValidateEntryName(name);
        var parent = selected is { IsPlaceholder: false } ? selected.IsDirectory ? selected.FullPath : Path.GetDirectoryName(selected.FullPath)! : root;
        if (selected is not null && !string.Equals(selected.WorkspaceRoot, root, FilePathComparison)) throw new IOException("A pasta selecionada não pertence ao workspace atual.");
        var relative = Path.GetRelativePath(root, Path.Combine(parent, name));
        await _workspaceMutation.WaitAsync();
        try
        {
            var path = directory ? await workspace.WorkspaceFileService.CreateDirectoryAsync(root, relative) : await workspace.WorkspaceFileService.CreateFileAsync(root, relative);
            if (string.Equals(root, workspace.WorkspaceRootPath, FilePathComparison) && FindWorkspaceNode(parent) is { } parentNode)
            { await LoadChildrenAsync(parentNode); parentNode.IsExpanded = true; }
            if (!directory) await OpenTextFileAsync(path);
        }
        finally { _workspaceMutation.Release(); }
    }
    private WorkspaceFileNodeViewModel? FindWorkspaceNode(string path)
    {
        var pending = new Stack<WorkspaceFileNodeViewModel>(workspace.WorkspaceFiles);
        while (pending.TryPop(out var node))
        {
            if (string.Equals(node.FullPath, path, FilePathComparison)) return node;
            foreach (var child in node.Children.Where(c => !c.IsPlaceholder)) pending.Push(child);
        }
        return null;
    }
    private static void ValidateEntryName(string name)
    {
        if (string.IsNullOrWhiteSpace(name) || name is "." or ".." || name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || name.Contains('/') || name.Contains('\\'))
            throw new ArgumentException("Informe apenas um nome válido para o item.");
    }
    private string RequireMutableNode(WorkspaceFileNodeViewModel node)
    {
        if (workspace.WorkspaceRootPath is not { } root || node.IsPlaceholder || !string.Equals(node.WorkspaceRoot, root, FilePathComparison) || !IsInsideWorkspace(node.FullPath))
            throw new IOException("Selecione um item dentro da raiz do workspace. A própria raiz não pode ser alterada.");
        return root;
    }
    private static bool AffectsFile(WorkspaceFileNodeViewModel node, string path) => string.Equals(path, node.FullPath, FilePathComparison) ||
        (node.IsDirectory && path.StartsWith(Path.TrimEndingDirectorySeparator(node.FullPath) + Path.DirectorySeparatorChar, FilePathComparison));
    internal async Task RenameWorkspaceNodeAsync(WorkspaceFileNodeViewModel node, string name)
    {
        ValidateEntryName(name); var root = RequireMutableNode(node);
        if (workspace.WorkspaceFileService is null) throw new InvalidOperationException("Serviço de arquivos indisponível.");
        await _workspaceMutation.WaitAsync();
        try
        {
            var target = await workspace.WorkspaceFileService.RenameAsync(root, Path.GetRelativePath(root, node.FullPath), name);
            foreach (var tab in workspace.Tabs.Where(t => AffectsFile(node, t.FilePath)))
            {
                var dirty = tab.IsDirty; tab.FilePath = target + tab.FilePath[node.FullPath.Length..]; tab.IsDirty = dirty;
            }
            if (string.Equals(root, workspace.WorkspaceRootPath, FilePathComparison) && FindWorkspaceNode(Path.GetDirectoryName(node.FullPath)!) is { } parent)
            {
                await LoadChildrenAsync(parent);
                workspace.SelectedWorkspaceFile = parent.Children.FirstOrDefault(child => string.Equals(child.FullPath, target, FilePathComparison)) ?? parent;
            }
            scheduleSave();
        }
        finally { _workspaceMutation.Release(); }
    }
    internal async Task DeleteWorkspaceNodeAsync(WorkspaceFileNodeViewModel node)
    {
        var root = RequireMutableNode(node);
        if (workspace.WorkspaceFileService is null) throw new InvalidOperationException("Serviço de arquivos indisponível.");
        await _workspaceMutation.WaitAsync();
        try
        {
            await workspace.WorkspaceFileService.MoveToTrashAsync(root, Path.GetRelativePath(root, node.FullPath));
            foreach (var tab in workspace.Tabs.Where(t => AffectsFile(node, t.FilePath)))
            {
                tab.FilePath = ""; tab.IsDirty = true;
                tab.Status = "Arquivo enviado para a lixeira. Use Salvar como para preservar este texto.";
            }
            if (string.Equals(root, workspace.WorkspaceRootPath, FilePathComparison) && FindWorkspaceNode(Path.GetDirectoryName(node.FullPath)!) is { } parent)
            {
                await LoadChildrenAsync(parent); workspace.SelectedWorkspaceFile = parent;
            }
            scheduleSave();
        }
        finally { _workspaceMutation.Release(); }
    }
}
