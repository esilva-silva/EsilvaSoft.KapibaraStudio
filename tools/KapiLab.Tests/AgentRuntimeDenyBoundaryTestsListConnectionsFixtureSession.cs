using System.Runtime.CompilerServices;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NUnit.Framework;
using System.Text.Json;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Tests;

internal sealed class AgentRuntimeDenyBoundaryTestsListConnectionsFixtureSession(AgentRuntimeDenyBoundaryTestsListConnectionsFixtureProvider owner) : IAgentSession
{
    private readonly TaskCompletionSource<AgentToolResult> _result =
        new(TaskCreationOptions.RunContinuationsAsynchronously);

    public async IAsyncEnumerable<AgentProviderEvent> RunTurnAsync(AgentTurnRequest request,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var callId = AgentToolCallId.New();
        owner.Requests.Add((owner.ToolName, owner.Arguments));
        yield return new(AgentEventKind.ToolRequested, ToolCallId: callId,
            ToolName: owner.ToolName, ArgumentsJson: owner.Arguments);
        var result = await _result.Task.WaitAsync(cancellationToken).ConfigureAwait(false);
        owner.Results.Add(result);
    }

    public Task SubmitToolResultAsync(AgentToolResult result, CancellationToken cancellationToken)
    {
        _result.TrySetResult(result);
        return Task.CompletedTask;
    }

    public Task SubmitApprovalAsync(AgentApprovalDecision decision, CancellationToken cancellationToken) =>
        Task.CompletedTask;

    public Task CancelTurnAsync(AgentTurnId turnId, CancellationToken cancellationToken) => Task.CompletedTask;

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}
