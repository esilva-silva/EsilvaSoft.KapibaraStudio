using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Testing;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class GatedAudit : IAgentAuditRepository
{
    public List<AgentAuditEvent> Events { get; } = [];
    public TaskCompletionSource TerminalEntered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public TaskCompletionSource Release { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public async Task AppendAsync(AgentAuditEvent entry, CancellationToken cancellationToken = default)
    {
        if (entry.ApprovalState == AgentAuditApprovalState.ApprovedOnce)
        {
            TerminalEntered.TrySetResult();
            await Release.Task.ConfigureAwait(false);
        }
        Events.Add(entry.Validate());
    }
    public Task<IReadOnlyList<AgentAuditEvent>> GetRecentAsync(int maximum = 100, CancellationToken cancellationToken = default)
        => throw new NotSupportedException();
    public Task<IReadOnlyList<AgentAuditEvent>> GetPendingAsync(int maximum = 100, CancellationToken cancellationToken = default)
        => throw new NotSupportedException();
}
