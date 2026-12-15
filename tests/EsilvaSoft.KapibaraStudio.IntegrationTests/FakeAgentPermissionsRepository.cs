using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Threading.Channels;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Desktop.Agents;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests;


internal sealed class FakeAgentPermissionsRepository(params AgentProviderPermissions[] initial) : IAgentProviderPermissionsRepository
{
    private readonly Dictionary<string, AgentProviderPermissions> _values = initial.ToDictionary(
        static permissions => permissions.ProviderId, StringComparer.Ordinal);

    public Task<AgentPersistenceResult<AgentProviderPermissions>> LoadAsync(string providerId,
        CancellationToken cancellationToken) => Task.FromResult(_values.TryGetValue(providerId, out var value)
            ? AgentPersistenceResult.Success(value)
            : AgentPersistenceResult.Failure<AgentProviderPermissions>(AgentPersistenceStatus.NotFound));

    public Task<AgentPersistenceResult<AgentProviderPermissions>> SaveAsync(AgentProviderPermissions permissions,
        long expectedRevision, CancellationToken cancellationToken)
    {
        var revision = _values.TryGetValue(permissions.ProviderId, out var current) ? current.Revision : 0;
        if (revision != expectedRevision)
            return Task.FromResult(AgentPersistenceResult.Failure<AgentProviderPermissions>(AgentPersistenceStatus.Conflict));
        var saved = permissions with { Revision = expectedRevision + 1 };
        _values[permissions.ProviderId] = saved;
        return Task.FromResult(AgentPersistenceResult.Success(saved));
    }
}
