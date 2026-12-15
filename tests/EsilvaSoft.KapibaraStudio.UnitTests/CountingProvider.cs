using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Desktop;
using EsilvaSoft.KapibaraStudio.Desktop.Agents;
using EsilvaSoft.KapibaraStudio.Infrastructure.Agents.ClaudeCode;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class CountingProvider(string id, AgentAuthenticationMethod method) : IAgentProvider
{
    public int StatusCalls { get; private set; }

    public string ProviderId => id;

    public AgentProviderDescriptor Describe() =>
        new(id, id, [method], new AgentProviderCapabilities { Chat = true, Streaming = true, UsesNetwork = true });

    public Task<AgentProviderStatus> GetStatusAsync(CancellationToken cancellationToken)
    {
        StatusCalls++;
        return Task.FromResult(new AgentProviderStatus(true, AgentProviderAuthState.Configured,
            new AgentProviderCapabilities { Chat = true, Streaming = true, UsesNetwork = true }, ["m"], "m"));
    }

    public Task<IAgentSession> CreateSessionAsync(AgentSessionOptions options, CancellationToken cancellationToken) =>
        throw new NotSupportedException("Nenhuma sessão nestes testes.");
}
