using System.Runtime.CompilerServices;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using NUnit.Framework;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

/// <summary>Adapter that ignores every token: its stream, stream disposal and interruption never complete.</summary>
internal sealed class RuntimeStreamTestIgnoringSession : IAgentSession
{
    private readonly TaskCompletionSource<bool> _never = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public TaskCompletionSource Entered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public TaskCompletionSource DisposedSignal { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public IAsyncEnumerable<AgentProviderEvent> RunTurnAsync(AgentTurnRequest request, CancellationToken cancellationToken)
    {
        Entered.TrySetResult();
        return new RuntimeStreamTestStuckStream(_never.Task);
    }

    public Task SubmitToolResultAsync(AgentToolResult result, CancellationToken cancellationToken) => _never.Task;

    public Task SubmitApprovalAsync(AgentApprovalDecision decision, CancellationToken cancellationToken) => _never.Task;

    public Task CancelTurnAsync(AgentTurnId turnId, CancellationToken cancellationToken) => _never.Task;

    public ValueTask DisposeAsync()
    {
        DisposedSignal.TrySetResult();
        return ValueTask.CompletedTask;
    }

}
