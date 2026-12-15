using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Desktop.Agents;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class ControlledSessions(IWorkspaceSessionRepository backing) : IWorkspaceSessionRepository
{
    private readonly Queue<SaveStep> _steps = new();
    public SaveStep Enqueue() { var step = new SaveStep(); _steps.Enqueue(step); return step; }
    public Task<WorkspaceSession> LoadSessionAsync(CancellationToken cancellationToken = default) => backing.LoadSessionAsync(cancellationToken);
    public async Task SaveSessionAsync(WorkspaceSession session, CancellationToken cancellationToken = default)
    {
        if (_steps.TryDequeue(out var step))
        {
            step.Entered.SetResult(session);
            await step.Completion.Task.WaitAsync(cancellationToken);
        }
        await backing.SaveSessionAsync(session, cancellationToken);
    }
}
