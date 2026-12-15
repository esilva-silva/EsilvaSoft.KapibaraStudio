using System.Text.Json;
using System.Text.Json.Nodes;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;
using EsilvaSoft.KapibaraStudio.Infrastructure;
using static EsilvaSoft.KapibaraStudio.IntegrationTests.EditorKeyBindingsTestFixture;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests;

internal sealed class FixedSessionRepository(WorkspaceSession session) : IWorkspaceSessionRepository
{
    public int SaveAttempts { get; private set; }
    public Task<WorkspaceSession> LoadSessionAsync(CancellationToken cancellationToken = default) => Task.FromResult(session);
    public Task SaveSessionAsync(WorkspaceSession value, CancellationToken cancellationToken = default) { SaveAttempts++; return Task.CompletedTask; }
}
