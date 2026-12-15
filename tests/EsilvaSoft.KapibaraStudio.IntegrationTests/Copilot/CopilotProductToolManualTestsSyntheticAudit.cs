#pragma warning disable GHCP001
using EsilvaSoft.KapibaraStudio.SystemAdapters.Copilot;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Copilot;
using EsilvaSoft.KapibaraStudio.Desktop.Agents;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;
using Avalonia.Headless;
using System.Text.Json;
using GitHub.Copilot;
using NUnit.Framework;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests.Copilot;

internal sealed class CopilotProductToolManualTestsSyntheticAudit : IAgentAuditRepository
{
    public List<AgentAuditEvent> Events { get; } = [];
    public Task AppendAsync(AgentAuditEvent entry, CancellationToken cancellationToken = default)
    {
        Events.Add(entry.Validate());
        return Task.CompletedTask;
    }
    public Task<IReadOnlyList<AgentAuditEvent>> GetRecentAsync(int maximum = 100, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<AgentAuditEvent>>(Events.TakeLast(maximum).ToArray());
    public Task<IReadOnlyList<AgentAuditEvent>> GetPendingAsync(int maximum = 100, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<AgentAuditEvent>>(Events.Where(item => item.Outcome == AgentAuditOutcome.Intent).ToArray());
}
#pragma warning restore GHCP001
