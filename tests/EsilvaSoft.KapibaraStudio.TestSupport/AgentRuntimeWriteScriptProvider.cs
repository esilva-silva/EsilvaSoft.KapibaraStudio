using System.Collections.Concurrent;
using System.Text.Json;
using System.Threading.Channels;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;


namespace EsilvaSoft.KapibaraStudio.Testing;

internal sealed class AgentRuntimeWriteScriptProvider(AgentRuntimeWriteScript script) : IAgentProvider
{
    private readonly ConcurrentQueue<AgentRuntimeWriteScriptSession> _sessions = new();

    public string ProviderId => AgentRuntimeWriteRig.ProviderId;

    public bool IsLocal => true;

    public IReadOnlyList<AgentRuntimeWriteScriptSession> Sessions => [.. _sessions];

    public Task<IAgentSession> CreateSessionAsync(AgentSessionOptions options, CancellationToken cancellationToken)
    {
        var session = new AgentRuntimeWriteScriptSession(script);
        _sessions.Enqueue(session);
        return Task.FromResult<IAgentSession>(session);
    }
}
