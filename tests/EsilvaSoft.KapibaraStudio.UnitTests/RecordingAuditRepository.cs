using System.Text;
using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class RecordingAuditRepository : IAgentAuditRepository
{
    public List<AgentAuditEvent> Events { get; } = [];
    public Func<AgentAuditEvent, CancellationToken, Task>? AppendHandler { get; init; }

    public async Task AppendAsync(AgentAuditEvent entry, CancellationToken cancellationToken = default)
    {
        entry.Validate();
        if (AppendHandler is { } handler) await handler(entry, cancellationToken);
        Events.Add(entry);
    }

    public Task<IReadOnlyList<AgentAuditEvent>> GetRecentAsync(int maximum = 100,
        CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<AgentAuditEvent>>(Events.TakeLast(maximum).ToArray());

    public Task<IReadOnlyList<AgentAuditEvent>> GetPendingAsync(int maximum = 100,
        CancellationToken cancellationToken = default)
    {
        var closed = Events.Where(item => item.Outcome != AgentAuditOutcome.Intent)
            .Select(item => item.InvocationId).ToHashSet();
        return Task.FromResult<IReadOnlyList<AgentAuditEvent>>(Events
            .Where(item => item.Outcome == AgentAuditOutcome.Intent && !closed.Contains(item.InvocationId))
            .Take(maximum).ToArray());
    }
}
