using System.Runtime.CompilerServices;
using Avalonia.Headless;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Desktop.Agents;
using EsilvaSoft.KapibaraStudio.Testing;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class RestoredConversationRepository(AgentConversation conversation) : IAgentConversationRepository
{
    public IReadOnlyList<AgentConversationSummary> Summaries { get; init; } = [];

    public Task<AgentPersistenceResult<IReadOnlyList<AgentConversationSummary>>> ListAsync(string? providerId, CancellationToken token) =>
        Task.FromResult(AgentPersistenceResult.Success(Summaries));
    public Task<AgentPersistenceResult<AgentConversation>> GetAsync(Guid id, CancellationToken token) =>
        Task.FromResult(id == conversation.Id ? AgentPersistenceResult.Success(conversation) :
            AgentPersistenceResult.Failure<AgentConversation>(AgentPersistenceStatus.NotFound));
    public Task<AgentPersistenceResult<AgentConversation>> SaveAsync(AgentConversation value, long expectedRevision, CancellationToken token) =>
        Task.FromResult(AgentPersistenceResult.Success(value));
    public Task<AgentPersistenceOutcome> DeleteAsync(Guid id, long? revision, CancellationToken token) =>
        Task.FromResult(AgentPersistenceOutcome.Success);
    public Task<AgentPersistenceResult<int>> DeleteAllAsync(string? providerId, CancellationToken token) =>
        Task.FromResult(AgentPersistenceResult.Success(0));
}
