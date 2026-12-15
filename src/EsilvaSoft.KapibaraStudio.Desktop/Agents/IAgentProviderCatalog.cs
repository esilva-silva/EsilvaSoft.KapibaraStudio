using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.Desktop.Agents;


/// <summary>
/// Registered providers and their effective availability, as last reported. Listing must not start authentication,
/// read the vault or call the network; the implementation refreshes statuses through
/// <see cref="AgentProviderCatalog.GetStatusAsync"/> on explicit actions.
/// </summary>
public interface IAgentProviderCatalog
{
    IReadOnlyList<AgentProviderPresentation> List();

    /// <summary>
    /// Explicit re-check of every provider's local configuration and vault presence, never network or authentication.
    /// Callers invoke it only from a user action (e.g. "Check availability", saving a key), because reading the vault
    /// may show an unlock prompt. The default does nothing: a catalog without live status keeps its listing.
    /// </summary>
    Task RefreshAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    /// <summary>
    /// Explicit re-check of a single provider ("Test connection"), so testing one provider never reads another
    /// provider's vault slot. The default refreshes everything.
    /// </summary>
    Task RefreshProviderAsync(string providerId, CancellationToken cancellationToken) => RefreshAsync(cancellationToken);
}
