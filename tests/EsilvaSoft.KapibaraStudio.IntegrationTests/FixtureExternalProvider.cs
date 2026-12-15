using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Application.Agents.Broker;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Desktop.Agents;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;
using EsilvaSoft.KapibaraStudio.Infrastructure;
using EsilvaSoft.KapibaraStudio.Infrastructure.Agents;
using EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Anthropic;
using EsilvaSoft.KapibaraStudio.Infrastructure.Agents.OpenAi;
using EsilvaSoft.KapibaraStudio.Infrastructure.LocalAi;
using Microsoft.Extensions.DependencyInjection;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests;

/// <summary>Credential-free external provider used only to prove AC-09; never touches the network.</summary>
internal sealed class FixtureExternalProvider : IAgentProvider
{
    public const string Id = "fixture-wiring";

    public string ProviderId => Id;

    public bool IsLocal => false;

    public AgentProviderDescriptor Describe() => new(Id, "Fixture externo", [AgentAuthenticationMethod.None],
        new AgentProviderCapabilities { Chat = true, Streaming = true, Evidence = AgentCapabilityEvidence.AutomatedContract });

    public Task<AgentProviderStatus> GetStatusAsync(CancellationToken cancellationToken) =>
        Task.FromResult(new AgentProviderStatus(true, AgentProviderAuthState.NotRequired,
            new AgentProviderCapabilities { Chat = true, Streaming = true, Evidence = AgentCapabilityEvidence.AutomatedContract }));

    public Task<IAgentSession> CreateSessionAsync(AgentSessionOptions options, CancellationToken cancellationToken) =>
        throw new NotSupportedException("Fixture: nenhum teste desta suíte cria sessão.");
}
