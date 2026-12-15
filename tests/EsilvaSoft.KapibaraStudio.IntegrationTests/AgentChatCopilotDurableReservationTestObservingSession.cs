using System.Runtime.CompilerServices;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests;

internal sealed class AgentChatCopilotDurableReservationTestObservingSession(AgentChatCopilotDurableReservationTestObservingProvider provider, IAgentConversationRepository conversations) : IAgentSession
{
    public async IAsyncEnumerable<AgentProviderEvent> RunTurnAsync(AgentTurnRequest request,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        provider.Requests.Add(request);
        provider.SendReads.Add(await conversations.GetAsync(request.ConversationId!.Value, cancellationToken));
        await foreach (var item in ScriptedAgentProvider.Reply(request, "resposta sintética").WithCancellation(cancellationToken))
            yield return item;
    }

    public Task SubmitToolResultAsync(AgentToolResult result, CancellationToken cancellationToken) => Task.CompletedTask;
    public Task SubmitApprovalAsync(AgentApprovalDecision decision, CancellationToken cancellationToken) => Task.CompletedTask;
    public Task CancelTurnAsync(AgentTurnId turnId, CancellationToken cancellationToken) => Task.CompletedTask;
    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}
