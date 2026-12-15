using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Application.Agents.Broker;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Infrastructure;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class UnavailableAudit : IAgentAuditRepository
{
    public Task AppendAsync(AgentAuditEvent entry, CancellationToken cancellationToken = default) =>
        throw new IOException("ledger locked");

    public Task<IReadOnlyList<AgentAuditEvent>> GetRecentAsync(int maximum = 100,
        CancellationToken cancellationToken = default) => throw new IOException("ledger locked");

    public Task<IReadOnlyList<AgentAuditEvent>> GetPendingAsync(int maximum = 100,
        CancellationToken cancellationToken = default) => throw new IOException("ledger locked");
}
