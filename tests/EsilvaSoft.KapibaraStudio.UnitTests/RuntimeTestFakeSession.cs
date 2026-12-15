using System.Runtime.CompilerServices;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using NUnit.Framework;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class RuntimeTestFakeSession(bool fail, bool emitToolRequest) : IAgentSession
{
    public bool FailNext { get; set; } = fail;

    public TaskCompletionSource Entered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public TaskCompletionSource Release { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public bool Disposed { get; private set; }

    public async IAsyncEnumerable<AgentProviderEvent> RunTurnAsync(
        AgentTurnRequest request,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        Entered.TrySetResult();
        yield return new(AgentEventKind.MessageStarted);
        if (FailNext)
        {
            throw new InvalidOperationException("SECRET_CONNECTION_URI");
        }

        if (emitToolRequest)
        {
            yield return new(AgentEventKind.ToolRequested, "untrusted tool call");
            yield break;
        }

        await Release.Task.WaitAsync(cancellationToken);
        yield return new(AgentEventKind.MessageDelta, "answer");
        yield return new(AgentEventKind.MessageCompleted);
        yield return new(AgentEventKind.MessageCompleted);
    }

    public Task CancelTurnAsync(AgentTurnId turnId, CancellationToken cancellationToken) => Task.CompletedTask;

    public Task SubmitToolResultAsync(AgentToolResult result, CancellationToken cancellationToken) => Task.CompletedTask;

    public Task SubmitApprovalAsync(AgentApprovalDecision decision, CancellationToken cancellationToken) => Task.CompletedTask;

    public ValueTask DisposeAsync()
    {
        Disposed = true;
        return ValueTask.CompletedTask;
    }
}
