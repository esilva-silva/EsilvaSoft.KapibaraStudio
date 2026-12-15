using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class EmptyFiles : IWorkspaceFileService
{
    public Task<IReadOnlyList<WorkspaceFileEntry>> ListAsync(string rootPath, string? relativeDirectory = null,
        CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<WorkspaceFileEntry>>([]);
    public Task<string> CreateFileAsync(string rootPath, string relativePath, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();
    public Task<string> CreateDirectoryAsync(string rootPath, string relativePath, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();
    public Task<string> RenameAsync(string rootPath, string relativePath, string newName, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();
    public Task MoveToTrashAsync(string rootPath, string relativePath, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();
}
