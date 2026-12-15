using EsilvaSoft.KapibaraStudio.SystemAdapters.Copilot;
using Avalonia.Headless;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Desktop.Agents;
using EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Copilot;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;
using NUnit.Framework;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class MemoryAuditRepository : IAgentAuditRepository
{
    private readonly List<AgentAuditEvent> _events = [];
    public Task AppendAsync(AgentAuditEvent entry, CancellationToken cancellationToken = default)
    {
        lock (_events) _events.Add(entry);
        return Task.CompletedTask;
    }
    public Task<IReadOnlyList<AgentAuditEvent>> GetRecentAsync(int maximum = 100, CancellationToken cancellationToken = default)
    {
        lock (_events) return Task.FromResult<IReadOnlyList<AgentAuditEvent>>(_events.Take(maximum).ToArray());
    }
    public Task<IReadOnlyList<AgentAuditEvent>> GetPendingAsync(int maximum = 100, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<AgentAuditEvent>>([]);
}
