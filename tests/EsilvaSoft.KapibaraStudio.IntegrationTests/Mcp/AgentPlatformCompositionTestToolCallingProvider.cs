using System.Collections.Concurrent;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests.Mcp;

/// <summary>Credential-free provider: each turn asks for one registry tool (or an approval) and reports the outcome.</summary>
internal sealed class AgentPlatformCompositionTestToolCallingProvider(string providerId, bool isLocal = false) : IAgentProvider
{
    public string ProviderId => providerId;

    public bool IsLocal => isLocal;

    public bool RequestApproval { get; set; }

    public ConcurrentQueue<AgentToolResult> Results { get; } = new();

    public Task<IAgentSession> CreateSessionAsync(AgentSessionOptions options, CancellationToken cancellationToken) =>
        Task.FromResult<IAgentSession>(new AgentPlatformCompositionTestSession(this));
}
