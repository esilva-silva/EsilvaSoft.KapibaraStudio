using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Application.Agents.Broker;
using EsilvaSoft.KapibaraStudio.Application.SchemaLearning;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;


namespace EsilvaSoft.KapibaraStudio.Testing;

internal sealed class AgentSessionMemoryAudit : IAgentAuditRepository
{
    public List<AgentAuditEvent> Events { get; } = [];
    public Func<AgentAuditEvent, CancellationToken, Task>? AppendHandler { get; set; }

    public async Task AppendAsync(AgentAuditEvent auditEvent, CancellationToken cancellationToken = default)
    {
        if (AppendHandler is { } handler) await handler(auditEvent, cancellationToken);
        lock (Events) Events.Add(auditEvent);
    }

    public Task<IReadOnlyList<AgentAuditEvent>> GetRecentAsync(int maximum = 100, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();

    public Task<IReadOnlyList<AgentAuditEvent>> GetPendingAsync(int maximum = 100, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();
}
