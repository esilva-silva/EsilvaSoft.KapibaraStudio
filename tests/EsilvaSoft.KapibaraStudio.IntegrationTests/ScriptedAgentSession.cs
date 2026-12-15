using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Threading.Channels;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Desktop.Agents;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests;


internal sealed class ScriptedAgentSession(ScriptedAgentProvider provider) : IAgentSession
{
    public ConcurrentQueue<AgentTurnRequest> Requests { get; } = new();

    public ConcurrentQueue<AgentApprovalDecision> Decisions { get; } = new();

    public ConcurrentQueue<AgentTurnId> Cancels { get; } = new();

    public TaskCompletionSource<AgentApprovalDecision> DecisionReceived { get; } =
        new(TaskCreationOptions.RunContinuationsAsynchronously);

    public bool Disposed { get; private set; }

    public IAsyncEnumerable<AgentProviderEvent> RunTurnAsync(AgentTurnRequest request, CancellationToken cancellationToken)
    {
        Requests.Enqueue(request);
        return provider.Script(this, request, cancellationToken);
    }

    public Task SubmitToolResultAsync(AgentToolResult result, CancellationToken cancellationToken) => Task.CompletedTask;

    public Task SubmitApprovalAsync(AgentApprovalDecision decision, CancellationToken cancellationToken)
    {
        Decisions.Enqueue(decision);
        DecisionReceived.TrySetResult(decision);
        return Task.CompletedTask;
    }

    public Task CancelTurnAsync(AgentTurnId turnId, CancellationToken cancellationToken)
    {
        Cancels.Enqueue(turnId);
        return Task.CompletedTask;
    }

    public ValueTask DisposeAsync()
    {
        Disposed = true;
        return ValueTask.CompletedTask;
    }
}
