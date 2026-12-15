using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;


/// <summary>
/// Production prompt until the approval UI is hosted in the main window (lote 6/10): no human channel exists, so
/// every write approval is <see cref="AgentWriteApprovalVerdict.Unavailable"/> and nothing is written.
/// </summary>
public sealed class FailClosedAgentWriteApprovalPrompt : IAgentWriteApprovalPrompt
{
    public Task<AgentApprovalOutcome?> RequestDecisionAsync(AgentWriteApprovalPrompt prompt,
        CancellationToken cancellationToken) => Task.FromResult<AgentApprovalOutcome?>(null);
}
