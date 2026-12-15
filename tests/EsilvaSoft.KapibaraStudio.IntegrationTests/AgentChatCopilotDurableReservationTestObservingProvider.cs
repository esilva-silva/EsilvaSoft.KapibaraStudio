using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests;

internal sealed class AgentChatCopilotDurableReservationTestObservingProvider(IAgentConversationRepository conversations) : IAgentProvider
{
    public string ProviderId => AgentChatCopilotDurableReservationTests.ProviderId;
    public List<AgentSessionOptions> Options { get; } = [];
    public List<AgentPersistenceResult<AgentConversation>> CreateReads { get; } = [];
    public List<AgentPersistenceResult<AgentConversation>> SendReads { get; } = [];
    public List<AgentTurnRequest> Requests { get; } = [];

    public async Task<IAgentSession> CreateSessionAsync(AgentSessionOptions options, CancellationToken cancellationToken)
    {
        Options.Add(options);
        CreateReads.Add(await conversations.GetAsync(options.ConversationId!.Value, cancellationToken));
        return new AgentChatCopilotDurableReservationTestObservingSession(this, conversations);
    }
}
