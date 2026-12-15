using System.Runtime.CompilerServices;
using Avalonia.Headless;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Desktop.Agents;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class AgentChatNativeToolObservationTestNativeReadProviderSession(Func<AgentTurnRequest, IAsyncEnumerable<AgentProviderEvent>> script, AgentTurnCancellationReport report, Action markStarted) : IAgentSession
{
    public IReadOnlyCollection<string> ObservableNativeTools { get; } = ["Read", "Glob", "Grep"];

    public AgentTurnCancellationReport GetCancellationReport(AgentTurnId turnId) => report;

    public IAsyncEnumerable<AgentProviderEvent> RunTurnAsync(AgentTurnRequest request, CancellationToken cancellationToken)
    {
        markStarted();
        return Forward(script(request), cancellationToken);
    }

    private static async IAsyncEnumerable<AgentProviderEvent> Forward(
        IAsyncEnumerable<AgentProviderEvent> source, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await foreach (var item in source.WithCancellation(cancellationToken))
        {
            yield return item;
        }
    }

    public Task SubmitToolResultAsync(AgentToolResult result, CancellationToken cancellationToken) =>
        Task.FromException(new InvalidOperationException("Sem tools do registry."));

    public Task SubmitApprovalAsync(AgentApprovalDecision decision, CancellationToken cancellationToken) =>
        Task.FromException(new NotSupportedException());

    public Task CancelTurnAsync(AgentTurnId turnId, CancellationToken cancellationToken) => Task.CompletedTask;

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}
