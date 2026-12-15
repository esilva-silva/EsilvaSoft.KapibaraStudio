using System.Runtime.CompilerServices;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;

internal sealed class AgentFixtureCommandFixtureSession(AgentFixtureCommandFixtureProvider owner) : IAgentSession
{
    public async IAsyncEnumerable<AgentProviderEvent> RunTurnAsync(AgentTurnRequest request,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        for (var call = 0; call < owner.Calls; call++)
        {
            owner.Completion = new(TaskCreationOptions.RunContinuationsAsynchronously);
            yield return new(AgentEventKind.ToolRequested, ToolCallId: AgentToolCallId.New(),
                ToolName: owner.Tool, ArgumentsJson: owner.Arguments);
            _ = await owner.Completion.Task.WaitAsync(cancellationToken);
        }
    }

    public Task SubmitToolResultAsync(AgentToolResult result, CancellationToken cancellationToken)
    {
        owner.Results.Add(result);
        owner.Completion.TrySetResult(result);
        return Task.CompletedTask;
    }

    public Task SubmitApprovalAsync(AgentApprovalDecision decision, CancellationToken cancellationToken) => Task.CompletedTask;
    public Task CancelTurnAsync(AgentTurnId turnId, CancellationToken cancellationToken) => Task.CompletedTask;
    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}
