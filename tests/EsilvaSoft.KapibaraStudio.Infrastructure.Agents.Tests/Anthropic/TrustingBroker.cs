using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Anthropic;
using NUnit.Framework;

namespace EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Tests.Anthropic;
internal sealed class TrustingBroker : IAgentInteractionAuthority
{
    public int ToolRequests;
    public Task<bool> ValidateToolRequestAsync(AgentSessionId sessionId, AgentTurnId turnId, AgentToolCallId toolCallId,
        CancellationToken cancellationToken)
    {
        Interlocked.Increment(ref ToolRequests);
        return Task.FromResult(true);
    }

    public Task<bool> ValidateToolResultAsync(AgentToolResult result, CancellationToken cancellationToken) => Task.FromResult(true);

    public Task<bool> ValidateApprovalRequestAsync(AgentSessionId sessionId, AgentTurnId turnId, AgentApprovalId approvalId,
        CancellationToken cancellationToken) => Task.FromResult(false);

    public Task<bool> ValidateApprovalDecisionAsync(AgentApprovalDecision decision, CancellationToken cancellationToken) =>
        Task.FromResult(false);
}
