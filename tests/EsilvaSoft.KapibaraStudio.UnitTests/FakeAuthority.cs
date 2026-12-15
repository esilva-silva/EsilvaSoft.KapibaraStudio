using System.Runtime.CompilerServices;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using NUnit.Framework;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class FakeAuthority : IAgentInteractionAuthority
{
    private AgentSessionId _session;
    private AgentTurnId _turn;
    private AgentToolCallId _call;
    private AgentApprovalId _approval;

    public bool AcceptToolResult { get; init; } = true;

    public bool AcceptApprovalDecision { get; init; } = true;

    public void Bind(AgentSessionId session, AgentTurnId turn, AgentToolCallId call, AgentApprovalId approval)
    {
        _session = session;
        _turn = turn;
        _call = call;
        _approval = approval;
    }

    public Task<bool> ValidateToolRequestAsync(AgentSessionId sessionId, AgentTurnId turnId,
        AgentToolCallId toolCallId, CancellationToken cancellationToken) =>
        Task.FromResult(sessionId == _session && turnId == _turn && toolCallId == _call);

    public Task<bool> ValidateToolResultAsync(AgentToolResult result, CancellationToken cancellationToken) =>
        Task.FromResult(AcceptToolResult && result.SessionId == _session && result.TurnId == _turn &&
            result.ToolCallId == _call);

    public Task<bool> ValidateApprovalRequestAsync(AgentSessionId sessionId, AgentTurnId turnId,
        AgentApprovalId approvalId, CancellationToken cancellationToken) =>
        Task.FromResult(sessionId == _session && turnId == _turn && approvalId == _approval);

    public Task<bool> ValidateApprovalDecisionAsync(AgentApprovalDecision decision, CancellationToken cancellationToken) =>
        Task.FromResult(AcceptApprovalDecision && decision.SessionId == _session && decision.TurnId == _turn &&
            decision.ApprovalId == _approval);
}
