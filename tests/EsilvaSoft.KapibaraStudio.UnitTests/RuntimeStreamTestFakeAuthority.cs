using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Threading.Channels;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using NUnit.Framework;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class RuntimeStreamTestFakeAuthority : IAgentInteractionAuthority
{
    public Func<AgentToolResult, bool> AcceptResult { get; init; } = static _ => true;

    public Func<AgentApprovalDecision, bool> AcceptDecision { get; init; } = static _ => true;

    public Action<AgentToolCallId>? OnToolRequest { get; set; }

    public Task<bool> ValidateToolRequestAsync(AgentSessionId sessionId, AgentTurnId turnId, AgentToolCallId toolCallId,
        CancellationToken cancellationToken)
    {
        OnToolRequest?.Invoke(toolCallId);
        return Task.FromResult(true);
    }

    public Task<bool> ValidateToolResultAsync(AgentToolResult result, CancellationToken cancellationToken) =>
        Task.FromResult(AcceptResult(result));

    public Task<bool> ValidateApprovalRequestAsync(AgentSessionId sessionId, AgentTurnId turnId, AgentApprovalId approvalId,
        CancellationToken cancellationToken) => Task.FromResult(true);

    public Task<bool> ValidateApprovalDecisionAsync(AgentApprovalDecision decision, CancellationToken cancellationToken) =>
        Task.FromResult(AcceptDecision(decision));
}
