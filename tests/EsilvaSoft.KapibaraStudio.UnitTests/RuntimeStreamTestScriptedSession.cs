using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Threading.Channels;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using NUnit.Framework;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class RuntimeStreamTestScriptedSession(RuntimeStreamTestTurnScript script) : IAgentSession
{
    private readonly Channel<AgentToolResult> _results = Channel.CreateUnbounded<AgentToolResult>();
    private readonly Channel<AgentApprovalDecision> _decisions = Channel.CreateUnbounded<AgentApprovalDecision>();

    public ConcurrentQueue<AgentToolResult> Results { get; } = new();

    public ConcurrentQueue<AgentApprovalDecision> Decisions { get; } = new();

    public AgentTurnRequest? LastRequest { get; private set; }

    public TaskCompletionSource Entered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public TaskCompletionSource Release { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public TaskCompletionSource TokenCancelled { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public TaskCompletionSource DisposedSignal { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public IAsyncEnumerable<AgentProviderEvent> RunTurnAsync(AgentTurnRequest request, CancellationToken cancellationToken)
    {
        LastRequest = request;
        cancellationToken.Register(() => TokenCancelled.TrySetResult());
        Entered.TrySetResult();
        return script(this, request, cancellationToken);
    }

    public async Task<AgentToolResult> NextResultAsync(CancellationToken cancellationToken) =>
        await _results.Reader.ReadAsync(cancellationToken);

    public async Task<AgentApprovalDecision> NextDecisionAsync(CancellationToken cancellationToken) =>
        await _decisions.Reader.ReadAsync(cancellationToken);

    public Task SubmitToolResultAsync(AgentToolResult result, CancellationToken cancellationToken)
    {
        Results.Enqueue(result);
        _results.Writer.TryWrite(result);
        return Task.CompletedTask;
    }

    public Task SubmitApprovalAsync(AgentApprovalDecision decision, CancellationToken cancellationToken)
    {
        Decisions.Enqueue(decision);
        _decisions.Writer.TryWrite(decision);
        return Task.CompletedTask;
    }

    public Task CancelTurnAsync(AgentTurnId turnId, CancellationToken cancellationToken) => Task.CompletedTask;

    public ValueTask DisposeAsync()
    {
        DisposedSignal.TrySetResult();
        return ValueTask.CompletedTask;
    }
}
