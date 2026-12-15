using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using static EsilvaSoft.KapibaraStudio.Testing.AgentWriteTestDoubles;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class ForwardingAudit(IAgentAuditRepository inner, Func<bool> failTerminals) : IAgentAuditRepository
{
    public Task AppendAsync(AgentAuditEvent entry, CancellationToken cancellationToken = default) =>
        failTerminals() && entry.Outcome != AgentAuditOutcome.Intent
            ? throw new IOException("terminal append lost")
            : inner.AppendAsync(entry, cancellationToken);

    public Task<IReadOnlyList<AgentAuditEvent>> GetRecentAsync(int maximum = 100,
        CancellationToken cancellationToken = default) => inner.GetRecentAsync(maximum, cancellationToken);

    public Task<IReadOnlyList<AgentAuditEvent>> GetPendingAsync(int maximum = 100,
        CancellationToken cancellationToken = default) => inner.GetPendingAsync(maximum, cancellationToken);
}
