using System.Runtime.CompilerServices;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;

internal sealed class AgentCatalogInvokeFixtureSession(AgentCatalogInvokeFixtureProvider owner) : IAgentSession
{
    public async IAsyncEnumerable<AgentProviderEvent> RunTurnAsync(AgentTurnRequest request,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        yield return new(AgentEventKind.ToolRequested, ToolCallId: AgentToolCallId.New(),
            ToolName: owner.ToolName, ArgumentsJson: owner.Arguments);
        owner.Results.Add(await owner.Completion.Task.WaitAsync(cancellationToken).ConfigureAwait(false));
    }

    public Task SubmitToolResultAsync(AgentToolResult result, CancellationToken cancellationToken)
    {
        owner.Completion.TrySetResult(result);
        return Task.CompletedTask;
    }

    public Task SubmitApprovalAsync(AgentApprovalDecision decision, CancellationToken cancellationToken) => Task.CompletedTask;
    public Task CancelTurnAsync(AgentTurnId turnId, CancellationToken cancellationToken) => Task.CompletedTask;
    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}
