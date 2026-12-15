using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.Testing;


internal sealed class ConcurrentMemoryAudit : IAgentAuditRepository
{
    private readonly object _gate = new();
    private readonly List<AgentAuditEvent> _events = [];

    public Func<AgentAuditEvent, bool> Fail { get; set; } = static _ => false;

    public IReadOnlyList<AgentAuditEvent> Events
    {
        get { lock (_gate) return _events.ToArray(); }
    }

    public Task AppendAsync(AgentAuditEvent entry, CancellationToken cancellationToken = default)
    {
        if (Fail(entry)) throw new IOException("ledger unavailable");
        lock (_gate) _events.Add(entry.Validate());
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<AgentAuditEvent>> GetRecentAsync(int maximum = 100,
        CancellationToken cancellationToken = default) => Task.FromResult(Events);

    public Task<IReadOnlyList<AgentAuditEvent>> GetPendingAsync(int maximum = 100,
        CancellationToken cancellationToken = default) => throw new NotSupportedException();
}
