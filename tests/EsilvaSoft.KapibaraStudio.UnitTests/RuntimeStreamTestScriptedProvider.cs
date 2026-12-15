using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Threading.Channels;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using NUnit.Framework;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class RuntimeStreamTestScriptedProvider(RuntimeStreamTestTurnScript script, string providerId = "scripted", bool isLocal = false) : IAgentProvider
{
    public bool IsLocal => isLocal;

    private readonly List<RuntimeStreamTestScriptedSession> _sessions = [];

    public string ProviderId => providerId;

    public IReadOnlyList<RuntimeStreamTestScriptedSession> Sessions
    {
        get
        {
            lock (_sessions)
            {
                return [.. _sessions];
            }
        }
    }

    public Task<IAgentSession> CreateSessionAsync(AgentSessionOptions options, CancellationToken cancellationToken)
    {
        var session = new RuntimeStreamTestScriptedSession(script);
        lock (_sessions)
        {
            _sessions.Add(session);
        }

        return Task.FromResult<IAgentSession>(session);
    }
}
