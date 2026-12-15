using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

/// <summary>
/// Workspace file picker of "+ Anexar": lists files of the Files panel folder off the UI thread, keeping only those that
/// <see cref="AgentWorkspacePaths.TryResolveInside"/> accepts (containment, alias segments, links and the exclusion globs
/// of the permissions), bounded in count. The listing is only names; nothing is read.
/// </summary>
public sealed partial class AgentWorkspaceFilePickerViewModel : ObservableObject
{
    private readonly IAgentWorkspacePathProbe? _pathProbe;
    private readonly IAgentWorkspaceFileCatalog? _catalog;
    public AgentWorkspaceFilePickerViewModel(IAgentWorkspacePathProbe? pathProbe = null, IAgentWorkspaceFileCatalog? catalog = null)
    {
        _pathProbe = pathProbe;
        _catalog = catalog;
    }
    public const int MaximumListed = 1000;
    private const int MaximumVisited = 20000;
    private static LocalizationViewModel Text => LocalizationViewModel.Current;
    private IReadOnlyList<AgentWorkspaceFileChoice> _all = [];
    private int _generation;

    public ObservableCollection<AgentWorkspaceFileChoice> Files { get; } = [];

    [ObservableProperty] private string _search = "";

    [ObservableProperty] private bool _isLoading;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasStatus))]
    private string _status = "";

    public bool HasStatus => Status.Length > 0;

    partial void OnSearchChanged(string value) => ApplyFilter();

    public async Task LoadAsync(string? folder, IReadOnlyList<string> exclusions, bool permitted, CancellationToken cancellationToken)
    {
        var generation = ++_generation;
        _all = [];
        Files.Clear();
        IsLoading = false;
        Search = "";
        if (!permitted)
        {
            Status = Text.Resolve("agentPickerNotPermitted");
            return;
        }

        if (!AgentWorkspacePaths.TryGetWorkspaceRoot(folder, out var root, _pathProbe))
        {
            Status = Text.Resolve("agentPickerNoWorkspace");
            return;
        }

        var capturedExclusions = exclusions.ToArray();
        if (!capturedExclusions.All(AgentWorkspaceExclusions.IsValidPattern))
        {
            Status = Text.Resolve("agentPickerInvalidExclusion");
            return;
        }

        IsLoading = true;
        Status = Text.Resolve("agentPickerLoading");
        try
        {
            if (_catalog is null) throw new InvalidOperationException("Workspace file catalog unavailable.");
            var listing = await _catalog.ListAsync(root, capturedExclusions, MaximumListed, MaximumVisited, cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            var files = listing.Files.Select(static file => new AgentWorkspaceFileChoice(file.FullPath, file.RelativePath)).ToArray();
            var truncated = listing.Truncated;
            if (generation != _generation)
            {
                return;
            }

            _all = files;
            ApplyFilter();
            Status = files.Length == 0 ? Text.Resolve("agentPickerEmpty")
                : truncated ? Text.Format("agentPickerTruncated", MaximumListed) : "";
        }
        catch (OperationCanceledException)
        {
            if (generation == _generation) Status = "";
        }
        catch (Exception)
        {
            if (generation == _generation)
            {
                Status = Text.Resolve("agentPickerFailed");
            }
        }
        finally
        {
            if (generation == _generation)
            {
                IsLoading = false;
            }
        }
    }

    private void ApplyFilter()
    {
        Files.Clear();
        var term = Search.Trim();
        foreach (var file in _all.Where(file => term.Length == 0 || file.RelativePath.Contains(term, StringComparison.OrdinalIgnoreCase)).Take(200))
        {
            Files.Add(file);
        }
    }

}
