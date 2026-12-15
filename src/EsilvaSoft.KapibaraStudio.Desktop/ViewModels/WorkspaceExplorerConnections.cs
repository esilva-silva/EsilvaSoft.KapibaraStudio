using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

internal sealed class WorkspaceExplorerConnections(WorkspaceViewModel workspace)
{
    private int _environmentRevision;
    internal void InvalidateEnvironment()
    {
        _environmentRevision++;
        foreach (var root in workspace.Roots) root.Invalidate(); workspace.SelectedNode = null;
        foreach (var tab in workspace.Tabs) tab.IsConnected = false;
        workspace.ExplorerStatus = workspace.Localization.Resolve("environmentUpdatedReopen");
    }

    internal async Task ReloadProfilesAsync()
    {
        var profiles = await workspace.Workspace.GetProfilesAsync();
        workspace.Profiles.Clear(); foreach (var profile in profiles) workspace.Profiles.Add(profile);
        foreach (var root in workspace.Roots.ToArray())
        {
            var reloaded = profiles.FirstOrDefault(profile => profile.Id == root.Profile.Id);
            // Testar conexão grava apenas o horário. O destino e as permissões continuam sujeitos à comparação.
            if (reloaded != (root.Profile with { TargetHost = null, LastConnectedAt = reloaded?.LastConnectedAt }))
            {
                root.Invalidate(); workspace.Roots.Remove(root);
                if (workspace.SelectedNode?.Profile.Id == root.Profile.Id) workspace.SelectedNode = null;
                workspace.ExplorerStatus = workspace.Localization.Resolve("profileChangedReopen");
            }
        }
        foreach (var profile in profiles)
            if (!workspace.Roots.Any(r => r.Profile.Id == profile.Id)) workspace.Roots.Add(CreateRoot(profile));
        foreach (var tab in workspace.Tabs)
        {
            var id = tab.Profile?.Id ?? tab.MissingProfileId;
            var profile = workspace.Profiles.FirstOrDefault(p => p.Id == id);
            // Re-evaluate access restrictions for future operations; an in-flight operation keeps its snapshot.
            tab.Profile = profile is null ? null : profile with { TargetHost = tab.Profile?.TargetHost ?? tab.MissingTargetHost };
            tab.IsConnected = profile is not null && IsProfileConnected(tab.Profile!);
        }
    }

    private ExplorerNodeViewModel CreateRoot(ConnectionProfile profile)
    {
        var root = new ExplorerNodeViewModel(workspace.Workspace, profile, profile.Name, metadata: workspace.Metadata);
        root.ConnectionChanged += (_, _) =>
        {
            // Only connected roots may refresh metadata remotely; disconnecting drops everything cached for the profile.
            if (root.IsConnected) workspace.Metadata.Connect(root.Profile); else workspace.Metadata.Disconnect(root.Profile.Id);
            foreach (var tab in workspace.Tabs.Where(t => t.Profile?.Id == profile.Id)) tab.IsConnected = IsProfileConnected(tab.Profile!);
        };
        return root;
    }

    internal bool IsProfileConnected(ConnectionProfile profile) => workspace.Roots.Any(r => r.Profile.Id == profile.Id && r.Profile.TargetHost == profile.TargetHost && r.IsConnected);

    internal async Task OpenConnectionAsync(ConnectionProfile profile)
    {
        var revision = _environmentRevision;
        var root = workspace.Roots.FirstOrDefault(r => r.Profile.Id == profile.Id);
        if (root is null) { root = CreateRoot(profile); workspace.Roots.Add(root); }
        await root.LoadAsync();
        if (revision != _environmentRevision || !workspace.Roots.Contains(root)) throw new InvalidOperationException(workspace.Localization.Resolve("targetChangedReopen"));
        if (!root.IsConnected) throw new InvalidOperationException(root.Message.Length > 0 ? root.Message : workspace.Localization.Resolve("connectionNotOpen"));
        root.IsExpanded = true;
        workspace.SelectedNode = root;
        workspace.ExplorerStatus = workspace.Localization.Format("explorerDatabasesLoaded", root.Children.Count);
        if (workspace.ActiveTab is { Profile: null, IsDirty: false }) workspace.BindActiveTab(root.Profile, root.Profile.DefaultDatabase ?? "", "");
        ApplySearch();
    }

    internal void Disconnect(ExplorerNodeViewModel node)
    {
        node.Root.Invalidate();
        foreach (var tab in workspace.Tabs.Where(t => t.Profile?.Id == node.Profile.Id)) tab.IsConnected = false;
        workspace.Details.Clear();
        workspace.ExplorerStatus = workspace.Localization.Resolve("connectionDisconnected");
    }

    internal async Task SelectInstanceAsync(ExplorerNodeViewModel node, string? host)
    {
        var root = workspace.Roots.FirstOrDefault(r => r.Profile.Id == node.Profile.Id);
        if (root is null) throw new InvalidOperationException(workspace.Localization.Resolve("profileRemovedReopen"));
        var profile = root.Profile with { TargetHost = host };
        var index = workspace.Roots.IndexOf(root);
        if (index < 0) return;
        Disconnect(root);
        workspace.Roots[index] = CreateRoot(profile);
        await OpenConnectionAsync(profile);
    }

    internal void ApplySearch()
    {
        foreach (var root in workspace.Roots) root.Filter(workspace.Search.Trim());
        if (!string.IsNullOrWhiteSpace(workspace.Search)) workspace.ExplorerStatus = workspace.Roots.Any(r => r.IsVisible) ? workspace.Localization.Resolve("loadedSearchLimited") : workspace.Localization.Resolve("loadedSearchNone");
        else if (workspace.Roots.Count > 0) workspace.ExplorerStatus = workspace.Localization.Resolve("expandDatabaseCollections");
    }

    // Loaded metadata only (Peek): typing never schedules a remote refresh in this path.
    internal EsilvaSoft.KapibaraStudio.Autocomplete.Core.SyntaxHighlighting.SyntaxNamespace[] KnownSyntaxNamespaces()
    {
        var names = new Dictionary<Guid, string>();
        foreach (var profile in workspace.Profiles) names.TryAdd(profile.Id, profile.Name);
        var result = workspace.Profiles.Select(profile => new EsilvaSoft.KapibaraStudio.Autocomplete.Core.SyntaxHighlighting.SyntaxNamespace(profile.Name)).ToList();
        foreach (var item in workspace.Metadata.SnapshotNamespaces(4096))
            if (names.TryGetValue(item.ProfileId, out var name)) result.Add(new(name, item.Database, item.Collection, item.Index));
        return result.Take(4096).ToArray();
    }

    internal string[] KnownAutocompleteNames(WorkspaceTabViewModel tab)
    {
        var names = workspace.Profiles.Select(profile => profile.Name).ToList();
        foreach (var root in workspace.Roots.Where(root => root.Profile.Id == tab.Profile?.Id))
        {
            var identity = ConnectionIdentity.From(root.Profile);
            foreach (var database in workspace.Metadata.GetDatabases(identity, MetadataAccess.Peek).Value ?? [])
            {
                names.Add(database);
                if (database == tab.Database)
                    names.AddRange((workspace.Metadata.GetCollections(identity, database, MetadataAccess.Peek).Value ?? []).Select(collection => collection.Name));
            }
        }
        return names.Distinct(StringComparer.Ordinal).Take(256).ToArray();
    }
}
