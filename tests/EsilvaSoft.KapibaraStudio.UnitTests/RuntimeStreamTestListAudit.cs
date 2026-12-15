using System.Runtime.CompilerServices;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using NUnit.Framework;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class RuntimeStreamTestListAudit : IAgentAuditRepository
{
    private readonly List<AgentAuditEvent> _events = [];

    public int Count
    {
        get
        {
            lock (_events)
            {
                return _events.Count;
            }
        }
    }

    public Task AppendAsync(AgentAuditEvent entry, CancellationToken cancellationToken = default)
    {
        lock (_events)
        {
            _events.Add(entry);
        }

        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<AgentAuditEvent>> GetRecentAsync(int maximum = 100, CancellationToken cancellationToken = default)
    {
        lock (_events)
        {
            return Task.FromResult<IReadOnlyList<AgentAuditEvent>>([.. _events.TakeLast(maximum)]);
        }
    }

    public Task<IReadOnlyList<AgentAuditEvent>> GetPendingAsync(int maximum = 100, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<AgentAuditEvent>>([]);
}
