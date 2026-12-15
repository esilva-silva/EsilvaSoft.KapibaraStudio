using System.Runtime.CompilerServices;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using NUnit.Framework;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class RuntimeStreamTestContractSession(
    Func<AgentTurnRequest, IAsyncEnumerable<AgentProviderEvent>> script,
    IReadOnlyCollection<string> observable,
    IReadOnlyCollection<string> errorCodes,
    Func<AgentTurnId, AgentTurnCancellationReport>? report) : IAgentSession
{
    private readonly List<AgentTurnId> _reported = [];

    public bool SupportsReasoning => true;

    public TaskCompletionSource Entered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public IReadOnlyList<AgentTurnId> ReportedTurns
    {
        get
        {
            lock (_reported)
            {
                return [.. _reported];
            }
        }
    }

    public IReadOnlyCollection<string> ObservableNativeTools => observable;

    public IReadOnlyCollection<string> ProviderErrorCodes => errorCodes;

    public AgentTurnCancellationReport GetCancellationReport(AgentTurnId turnId)
    {
        lock (_reported)
        {
            _reported.Add(turnId);
        }

        return report?.Invoke(turnId) ?? AgentTurnCancellationReport.NotReported;
    }

    public IAsyncEnumerable<AgentProviderEvent> RunTurnAsync(AgentTurnRequest request, CancellationToken cancellationToken)
    {
        Entered.TrySetResult();
        return WithToken(script(request), cancellationToken);
    }

    private static async IAsyncEnumerable<AgentProviderEvent> WithToken(
        IAsyncEnumerable<AgentProviderEvent> source, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await foreach (var item in source.WithCancellation(cancellationToken))
        {
            yield return item;
        }
    }

    public Task SubmitToolResultAsync(AgentToolResult result, CancellationToken cancellationToken) => Task.CompletedTask;

    public Task SubmitApprovalAsync(AgentApprovalDecision decision, CancellationToken cancellationToken) => Task.CompletedTask;

    public Task CancelTurnAsync(AgentTurnId turnId, CancellationToken cancellationToken) => Task.CompletedTask;

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}
