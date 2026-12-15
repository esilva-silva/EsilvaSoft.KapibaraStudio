using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Threading.Channels;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Desktop.Agents;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests;


/// <summary>Test provider without credentials. Each turn runs the configured script.</summary>
internal sealed class ScriptedAgentProvider(string providerId) : IAgentProvider
{
    public string ProviderId { get; } = providerId;

    public Func<ScriptedAgentSession, AgentTurnRequest, CancellationToken, IAsyncEnumerable<AgentProviderEvent>> Script { get; set; } =
        (_, request, _) => Reply(request, "ok");

    public ConcurrentQueue<ScriptedAgentSession> Sessions { get; } = new();

    public ConcurrentQueue<AgentSessionOptions> Options { get; } = new();

    public Task<IAgentSession> CreateSessionAsync(AgentSessionOptions options, CancellationToken cancellationToken)
    {
        Options.Enqueue(options);
        var session = new ScriptedAgentSession(this);
        Sessions.Enqueue(session);
        return Task.FromResult<IAgentSession>(session);
    }

    public static async IAsyncEnumerable<AgentProviderEvent> Reply(AgentTurnRequest request, string text)
    {
        await Task.Yield();
        var id = AgentMessageId.New();
        yield return new(AgentEventKind.MessageStarted, MessageId: id);
        yield return new(AgentEventKind.MessageDelta, text, MessageId: id);
        yield return new(AgentEventKind.MessageCompleted, MessageId: id);
    }
}
