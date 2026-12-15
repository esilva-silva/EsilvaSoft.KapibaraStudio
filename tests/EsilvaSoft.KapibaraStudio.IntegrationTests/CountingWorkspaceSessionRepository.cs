using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests;

internal sealed class CountingWorkspaceSessionRepository(IWorkspaceSessionRepository repository) : IWorkspaceSessionRepository
{
    private int _saveAttempts;
    public int SaveAttempts => Volatile.Read(ref _saveAttempts);

    public Task<WorkspaceSession> LoadSessionAsync(CancellationToken cancellationToken = default) =>
        repository.LoadSessionAsync(cancellationToken);

    public Task SaveSessionAsync(WorkspaceSession session, CancellationToken cancellationToken = default)
    {
        Interlocked.Increment(ref _saveAttempts);
        return repository.SaveSessionAsync(session, cancellationToken);
    }
}
