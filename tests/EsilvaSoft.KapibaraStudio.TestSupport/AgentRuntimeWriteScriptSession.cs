using System.Collections.Concurrent;
using System.Text.Json;
using System.Threading.Channels;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;


namespace EsilvaSoft.KapibaraStudio.Testing;

internal sealed class AgentRuntimeWriteScriptSession(AgentRuntimeWriteScript script) : IAgentSession
{
    private readonly Channel<AgentToolResult> _results = Channel.CreateUnbounded<AgentToolResult>();

    public ConcurrentQueue<AgentToolResult> Results { get; } = new();

    /// <summary>Registry write approvals never reach the provider; anything here is a routing defect.</summary>
    public ConcurrentQueue<AgentApprovalDecision> Decisions { get; } = new();

    public IAsyncEnumerable<AgentProviderEvent> RunTurnAsync(AgentTurnRequest request, CancellationToken cancellationToken) =>
        script(this, request, cancellationToken);

    public async Task<AgentToolResult> NextResultAsync(CancellationToken cancellationToken) =>
        await _results.Reader.ReadAsync(cancellationToken);

    public Task SubmitToolResultAsync(AgentToolResult result, CancellationToken cancellationToken)
    {
        Results.Enqueue(result);
        _results.Writer.TryWrite(result);
        return Task.CompletedTask;
    }

    public Task SubmitApprovalAsync(AgentApprovalDecision decision, CancellationToken cancellationToken)
    {
        Decisions.Enqueue(decision);
        return Task.CompletedTask;
    }

    public Task CancelTurnAsync(AgentTurnId turnId, CancellationToken cancellationToken) => Task.CompletedTask;

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}
