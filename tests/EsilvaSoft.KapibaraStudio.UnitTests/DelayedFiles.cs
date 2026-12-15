using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;
using EsilvaSoft.KapibaraStudio.Infrastructure;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class DelayedFiles : IWorkspaceFileService
{
    public TaskCompletionSource<IReadOnlyList<WorkspaceFileEntry>> First { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public CancellationToken FirstToken { get; private set; }
    public bool DelayFirst { get; set; } = true;
    public string? Trashed { get; private set; }
    private int _calls;
    public Task<IReadOnlyList<WorkspaceFileEntry>> ListAsync(string rootPath, string? relativeDirectory = null, CancellationToken cancellationToken = default)
    {
        if (++_calls == 1 && DelayFirst) { FirstToken = cancellationToken; return First.Task; }
        return Task.FromResult<IReadOnlyList<WorkspaceFileEntry>>([]);
    }
    public Task<string> CreateFileAsync(string rootPath, string relativePath, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public Task<string> CreateDirectoryAsync(string rootPath, string relativePath, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public Task<string> RenameAsync(string rootPath, string relativePath, string newName, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public Task MoveToTrashAsync(string rootPath, string relativePath, CancellationToken cancellationToken = default) { Trashed = relativePath; return Task.CompletedTask; }
}
