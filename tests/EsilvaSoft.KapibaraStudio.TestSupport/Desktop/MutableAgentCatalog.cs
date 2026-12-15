using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Desktop.Agents;

namespace EsilvaSoft.KapibaraStudio.Testing;


/// <summary>Catalog double whose entries tests rewrite between explicit refreshes; counts both refresh kinds.</summary>
internal sealed class MutableAgentCatalog(params AgentProviderPresentation[] providers) : IAgentProviderCatalog
{
    public List<AgentProviderPresentation> Providers { get; } = [.. providers];

    public int FullRefreshes { get; private set; }

    public List<string> ProviderRefreshes { get; } = [];

    /// <summary>Applied on the next per-provider refresh (what the provider would report after the action).</summary>
    public Func<AgentProviderPresentation, AgentProviderPresentation>? OnRefresh { get; set; }

    public IReadOnlyList<AgentProviderPresentation> List() => [.. Providers];

    public Task RefreshAsync(CancellationToken cancellationToken)
    {
        FullRefreshes++;
        return Task.CompletedTask;
    }

    public Task RefreshProviderAsync(string providerId, CancellationToken cancellationToken)
    {
        ProviderRefreshes.Add(providerId);
        if (OnRefresh is { } update)
        {
            for (var i = 0; i < Providers.Count; i++)
            {
                if (Providers[i].ProviderId == providerId)
                {
                    Providers[i] = update(Providers[i]);
                }
            }
        }

        return Task.CompletedTask;
    }

    /// <summary>Claude Code entry: CLI-delegated and external.</summary>
    public static AgentProviderPresentation Subscription(bool available = true, AgentProviderAuthState auth = AgentProviderAuthState.Configured,
        string? reason = null) =>
        new(FakeCliAccountManager.ProviderId, "Claude Code (CLI oficial)", AgentDataDestinationKind.External, available,
            available ? ["sonnet", "opus", "haiku"] : [], [AgentAuthenticationMethod.OfficialCliDelegated], auth,
            UnavailableReason: available ? null : reason, FamilyName: "Claude Code");

    /// <summary>"Claude (Anthropic API)"-like entry: API key, same family label.</summary>
    public static AgentProviderPresentation Api(AgentProviderAuthState auth = AgentProviderAuthState.Configured) =>
        new("api-key", "Claude (Anthropic API)", AgentDataDestinationKind.External, auth == AgentProviderAuthState.Configured,
            ["claude-sonnet"], [AgentAuthenticationMethod.ApiKey], auth, SupportsToolCalling: true, FamilyName: "Claude");
}
