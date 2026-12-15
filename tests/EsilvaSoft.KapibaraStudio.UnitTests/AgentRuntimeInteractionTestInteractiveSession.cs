using System.Runtime.CompilerServices;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using NUnit.Framework;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class AgentRuntimeInteractionTestInteractiveSession : IAgentSession
{
    private readonly TaskCompletionSource _toolReceived = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource _approvalReceived = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public AgentToolCallId CallId { get; } = AgentToolCallId.New();

    public AgentApprovalId ApprovalId { get; } = AgentApprovalId.New();

    public bool SpoofApproval { get; set; }

    public AgentToolResult? ReceivedResult { get; private set; }

    public TaskCompletionSource ToolRequestEntered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public AgentApprovalDecision? ReceivedDecision { get; private set; }

    public async IAsyncEnumerable<AgentProviderEvent> RunTurnAsync(AgentTurnRequest request,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        if (SpoofApproval)
        {
            yield return new(AgentEventKind.ApprovalGranted, ApprovalId: ApprovalId);
            yield break;
        }

        yield return new(AgentEventKind.ToolRequested, ToolCallId: CallId);
        ToolRequestEntered.TrySetResult();
        await _toolReceived.Task.WaitAsync(cancellationToken);
        yield return new(AgentEventKind.ApprovalRequested, ApprovalId: ApprovalId);
        await _approvalReceived.Task.WaitAsync(cancellationToken);
        yield return new(AgentEventKind.MessageStarted);
        yield return new(AgentEventKind.MessageDelta, "done");
        yield return new(AgentEventKind.MessageCompleted);
    }

    public Task SubmitToolResultAsync(AgentToolResult result, CancellationToken cancellationToken)
    {
        ReceivedResult = result;
        _toolReceived.TrySetResult();
        return Task.CompletedTask;
    }

    public Task SubmitApprovalAsync(AgentApprovalDecision decision, CancellationToken cancellationToken)
    {
        ReceivedDecision = decision;
        _approvalReceived.TrySetResult();
        return Task.CompletedTask;
    }

    public Task CancelTurnAsync(AgentTurnId turnId, CancellationToken cancellationToken) => Task.CompletedTask;

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}
