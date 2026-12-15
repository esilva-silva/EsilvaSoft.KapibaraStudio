using System.Reflection;
using Avalonia.Headless;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Desktop.Agents;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class RecordingConversationRepository : IAgentConversationRepository
{
    public int SaveCalls { get; private set; }
    public TaskCompletionSource FirstSaveEntered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource _releaseFirstSave = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public void ReleaseFirstSave() => _releaseFirstSave.TrySetResult();

    public Task<AgentPersistenceResult<IReadOnlyList<AgentConversationSummary>>> ListAsync(
        string? providerId, CancellationToken cancellationToken) => Task.FromResult(
            AgentPersistenceResult.Success<IReadOnlyList<AgentConversationSummary>>([]));

    public Task<AgentPersistenceResult<AgentConversation>> GetAsync(Guid conversationId, CancellationToken cancellationToken) =>
        Task.FromResult(AgentPersistenceResult.Failure<AgentConversation>(AgentPersistenceStatus.NotFound));

    public async Task<AgentPersistenceResult<AgentConversation>> SaveAsync(
        AgentConversation conversation, long expectedRevision, CancellationToken cancellationToken)
    {
        SaveCalls++;
        if (SaveCalls == 1)
        {
            FirstSaveEntered.TrySetResult();
            await _releaseFirstSave.Task.WaitAsync(cancellationToken);
        }

        return AgentPersistenceResult.Success(conversation with { Revision = expectedRevision + 1 });
    }

    public Task<AgentPersistenceOutcome> DeleteAsync(Guid conversationId, long? expectedRevision,
        CancellationToken cancellationToken) => Task.FromResult(AgentPersistenceOutcome.Success);

    public Task<AgentPersistenceResult<int>> DeleteAllAsync(string? providerId,
        CancellationToken cancellationToken) => Task.FromResult(AgentPersistenceResult.Success(0));
}
