using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Application.Agents.Broker;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Infrastructure;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

// Forwards to the real LiteDB ledger but fails every terminal append, simulating a crash after the read.
internal sealed class TerminalFailingAudit(IAgentAuditRepository inner) : IAgentAuditRepository
{
    public bool FailTerminals { get; set; } = true;

    public Task AppendAsync(AgentAuditEvent entry, CancellationToken cancellationToken = default) =>
        FailTerminals && entry.Outcome != AgentAuditOutcome.Intent
            ? throw new IOException("terminal append lost")
            : inner.AppendAsync(entry, cancellationToken);

    public Task<IReadOnlyList<AgentAuditEvent>> GetRecentAsync(int maximum = 100,
        CancellationToken cancellationToken = default) => inner.GetRecentAsync(maximum, cancellationToken);

    public Task<IReadOnlyList<AgentAuditEvent>> GetPendingAsync(int maximum = 100,
        CancellationToken cancellationToken = default) => inner.GetPendingAsync(maximum, cancellationToken);
}
