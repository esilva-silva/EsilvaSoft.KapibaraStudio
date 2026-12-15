using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;
using EsilvaSoft.KapibaraStudio.Infrastructure;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

// Only the contract used by this navigation scenario is simulated. Containment, byte encoding and native
// filesystem semantics belong to the real adapter's integration tests.
internal sealed class NavigationFiles(MemoryTextFiles texts) : IWorkspaceFileService
{
    private readonly Dictionary<string, bool> _entries = new(StringComparer.Ordinal);
    public Task<IReadOnlyList<WorkspaceFileEntry>> ListAsync(string rootPath, string? relativeDirectory = null,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var parent = Path.Combine(rootPath, relativeDirectory ?? string.Empty);
        return Task.FromResult<IReadOnlyList<WorkspaceFileEntry>>(_entries
            .Where(entry => Path.GetDirectoryName(entry.Key) == parent)
            .Select(entry => new WorkspaceFileEntry(Path.GetFileName(entry.Key), entry.Key, entry.Value)).ToArray());
    }
    public async Task<string> CreateFileAsync(string rootPath, string relativePath, CancellationToken cancellationToken = default)
    {
        var path = Path.Combine(rootPath, relativePath);
        await texts.SaveAsync(path, string.Empty, cancellationToken: cancellationToken);
        _entries.Add(path, false);
        return path;
    }
    public Task<string> CreateDirectoryAsync(string rootPath, string relativePath, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var path = Path.Combine(rootPath, relativePath);
        _entries.Add(path, true);
        return Task.FromResult(path);
    }
    public Task<string> RenameAsync(string rootPath, string relativePath, string newName, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var source = Path.Combine(rootPath, relativePath);
        var target = Path.Combine(Path.GetDirectoryName(source)!, newName);
        var descendants = _entries.Where(entry => entry.Key == source || entry.Key.StartsWith(source + Path.DirectorySeparatorChar, StringComparison.Ordinal)).ToArray();
        foreach (var entry in descendants)
        {
            _entries.Remove(entry.Key);
            _entries.Add(target + entry.Key[source.Length..], entry.Value);
        }
        return Task.FromResult(target);
    }
    public Task MoveToTrashAsync(string rootPath, string relativePath, CancellationToken cancellationToken = default) => throw new NotSupportedException();
}
