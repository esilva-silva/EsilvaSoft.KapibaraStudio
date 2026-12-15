using Avalonia.Headless;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Desktop.Agents;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class RecordingRepository : IAgentConversationRepository
{
    public int SaveCalls { get; private set; }
    public bool FailSaves { get; init; }
    public bool FailDeletes { get; set; }
    public int DeleteAllCalls { get; private set; }
    public AgentConversation? Stored { get; set; }
    public AgentConversationSummary? Unreadable { get; set; }
    public int DeleteCalls { get; private set; }

    public Task<AgentPersistenceResult<IReadOnlyList<AgentConversationSummary>>> ListAsync(
        string? providerId, CancellationToken cancellationToken) => Task.FromResult(
            AgentPersistenceResult.Success<IReadOnlyList<AgentConversationSummary>>(
                (Stored is { } stored && (providerId is null || string.Equals(stored.ProviderId, providerId, StringComparison.Ordinal))
                    ? new[] { new AgentConversationSummary(stored.Id, stored.ProviderId, stored.Title, stored.UpdatedAt, stored.Revision) }
                    : [])
                .Concat(Unreadable is { } unreadable &&
                        (providerId is null || string.Equals(unreadable.ProviderId, providerId, StringComparison.Ordinal))
                    ? [unreadable]
                    : []).ToArray()));

    public Task<AgentPersistenceResult<AgentConversation>> GetAsync(Guid conversationId, CancellationToken cancellationToken) =>
        Task.FromResult(Stored is { } stored && stored.Id == conversationId
            ? AgentPersistenceResult.Success(stored)
            : Unreadable is { } unreadable && unreadable.Id == conversationId
                ? AgentPersistenceResult.Failure<AgentConversation>(AgentPersistenceStatus.Unreadable, "DocumentUnreadable")
                : AgentPersistenceResult.Failure<AgentConversation>(AgentPersistenceStatus.NotFound));

    public Task<AgentPersistenceResult<AgentConversation>> SaveAsync(
        AgentConversation conversation, long expectedRevision, CancellationToken cancellationToken)
    {
        SaveCalls++;
        if (FailSaves)
            return Task.FromResult(AgentPersistenceResult.Failure<AgentConversation>(AgentPersistenceStatus.Failed, "StoreFailed"));
        Stored = conversation with { Revision = expectedRevision + 1 };
        return Task.FromResult(AgentPersistenceResult.Success(Stored));
    }

    public Task<AgentPersistenceOutcome> DeleteAsync(Guid conversationId, long? expectedRevision,
        CancellationToken cancellationToken)
    {
        DeleteCalls++;
        if (FailDeletes) return Task.FromResult(new AgentPersistenceOutcome(AgentPersistenceStatus.Failed, "StoreFailed"));
        if (Stored?.Id == conversationId) Stored = null;
        return Task.FromResult(AgentPersistenceOutcome.Success);
    }

    public Task<AgentPersistenceResult<int>> DeleteAllAsync(string? providerId,
        CancellationToken cancellationToken)
    {
        DeleteAllCalls++;
        if (FailDeletes)
            return Task.FromResult(AgentPersistenceResult.Failure<int>(AgentPersistenceStatus.Failed, "StoreFailed"));
        var deleted = 0;
        if (Stored is { } stored && (providerId is null || string.Equals(stored.ProviderId, providerId, StringComparison.Ordinal)))
        {
            Stored = null;
            deleted++;
        }
        if (Unreadable is { } unreadable && (providerId is null || string.Equals(unreadable.ProviderId, providerId, StringComparison.Ordinal)))
        {
            Unreadable = null;
            deleted++;
        }
        return Task.FromResult(AgentPersistenceResult.Success(deleted));
    }
}
