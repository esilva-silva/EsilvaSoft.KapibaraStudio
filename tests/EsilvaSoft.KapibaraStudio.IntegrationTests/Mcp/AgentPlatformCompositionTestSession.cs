using System.Runtime.CompilerServices;
using System.Threading.Channels;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests.Mcp;

internal sealed class AgentPlatformCompositionTestSession(AgentPlatformCompositionTestToolCallingProvider owner) : IAgentSession
{
    private readonly Channel<AgentToolResult> _results = Channel.CreateUnbounded<AgentToolResult>();

    public async IAsyncEnumerable<AgentProviderEvent> RunTurnAsync(
        AgentTurnRequest request, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await Task.Yield();
        if (owner.RequestApproval)
        {
            yield return new(AgentEventKind.ApprovalRequested, ApprovalId: AgentApprovalId.New());
            yield break;
        }

        yield return new(AgentEventKind.ToolRequested, ToolCallId: AgentToolCallId.New(),
            ToolName: AgentToolRegistry.ListConnectionsToolName, ArgumentsJson: "{}");
        var result = await _results.Reader.ReadAsync(cancellationToken);
        var message = AgentMessageId.New();
        yield return new(AgentEventKind.MessageStarted, MessageId: message);
        yield return new(AgentEventKind.MessageDelta, result.Status.ToString(), MessageId: message);
        yield return new(AgentEventKind.MessageCompleted, MessageId: message);
    }

    public Task SubmitToolResultAsync(AgentToolResult result, CancellationToken cancellationToken)
    {
        owner.Results.Enqueue(result);
        _results.Writer.TryWrite(result);
        return Task.CompletedTask;
    }

    public Task SubmitApprovalAsync(AgentApprovalDecision decision, CancellationToken cancellationToken) => Task.CompletedTask;

    public Task CancelTurnAsync(AgentTurnId turnId, CancellationToken cancellationToken) => Task.CompletedTask;

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}
