using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Threading.Channels;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Desktop.Agents;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests;


internal sealed class FakeApprovalDetailsSource(AgentApprovalDetails? details) : IAgentApprovalDetailsSource
{
    public AgentApprovalDetails? Details { get; set; } = details;

    public Task<AgentApprovalDetails?> DescribeAsync(AgentSessionId sessionId, AgentTurnId turnId, AgentApprovalId approvalId,
        CancellationToken cancellationToken) => Task.FromResult(Details);
}
