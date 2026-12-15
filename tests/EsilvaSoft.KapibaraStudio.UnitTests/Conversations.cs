using Avalonia.Headless;
using Avalonia.Threading;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Desktop.Agents;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class Conversations : IAgentConversationRepository
{
    public AgentConversation? Stored { get; set; }
    public int Saves { get; private set; }
    public Task<AgentPersistenceResult<IReadOnlyList<AgentConversationSummary>>> ListAsync(string? providerId, CancellationToken token) =>
        Task.FromResult(AgentPersistenceResult.Success<IReadOnlyList<AgentConversationSummary>>([]));
    public Task<AgentPersistenceResult<AgentConversation>> GetAsync(Guid id, CancellationToken token) =>
        Task.FromResult(Stored is { } stored && stored.Id == id ? AgentPersistenceResult.Success(stored)
            : AgentPersistenceResult.Failure<AgentConversation>(AgentPersistenceStatus.NotFound));
    public Task<AgentPersistenceResult<AgentConversation>> SaveAsync(AgentConversation value, long expectedRevision, CancellationToken token)
    {
        Saves++;
        Stored = value with { Revision = expectedRevision + 1 };
        return Task.FromResult(AgentPersistenceResult.Success(Stored));
    }
    public Task<AgentPersistenceOutcome> DeleteAsync(Guid id, long? revision, CancellationToken token) =>
        Task.FromResult(AgentPersistenceOutcome.Success);
    public Task<AgentPersistenceResult<int>> DeleteAllAsync(string? providerId, CancellationToken token) =>
        Task.FromResult(AgentPersistenceResult.Success(0));
}
