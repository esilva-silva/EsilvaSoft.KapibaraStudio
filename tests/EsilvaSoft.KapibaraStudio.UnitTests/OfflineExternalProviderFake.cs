using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

/// <summary>
/// Provider externo falso que nunca funciona: simula OpenAI/Claude ausentes, sem credencial válida e sem rede.
/// Implementa só o obrigatório de <see cref="IAgentProvider"/> — os membros default (<c>IsLocal</c>,
/// <c>Describe</c>, <c>GetStatusAsync</c>) já bastam para descrever "indisponível" sem nenhum efeito colateral.
/// </summary>
internal sealed class OfflineExternalProviderFake(string providerId, string reason, AgentProviderAuthState authState) : IAgentProvider
{
    public string ProviderId => providerId;

    public Task<AgentProviderStatus> GetStatusAsync(CancellationToken cancellationToken) =>
        Task.FromResult(new AgentProviderStatus(false, authState, AgentProviderCapabilities.None, unavailableCode: reason));

    public Task<IAgentSession> CreateSessionAsync(AgentSessionOptions options, CancellationToken cancellationToken) =>
        Task.FromException<IAgentSession>(new InvalidOperationException(
            $"Provider externo '{providerId}' indisponível neste teste: {reason} (sem rede/credencial)."));
}
