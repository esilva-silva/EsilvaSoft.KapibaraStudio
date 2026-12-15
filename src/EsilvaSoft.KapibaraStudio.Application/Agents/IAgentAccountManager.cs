namespace EsilvaSoft.KapibaraStudio.Application.Agents;


/// <summary>
/// Provider-neutral operations for accounts delegated to an official runtime. Checks recognize authentication
/// maintained by that runtime, never open interactive login and never call a model or create a chat session.
/// Presentation metadata and workspace read-scope previews are separate contracts. Providers using API credentials
/// or local models remain on their existing credential/status ports, without artificial CLI account operations.
/// </summary>
public interface IAgentAccountManager
{
    /// <summary>Static check policy, without process, network, filesystem or credential-store access.</summary>
    AgentAccountCheckPolicy DescribeCheckPolicy(string providerId);

    /// <summary>
    /// Actively queries official runtime installation/account status and, where supported, publishes available models
    /// through the existing provider catalog. It never exposes credentials or sends prompts, files or MongoDB context.
    /// </summary>
    Task<AgentAccountStatus> CheckAsync(string providerId, CancellationToken cancellationToken);

    /// <summary>Starts the official interactive sign-in only after the user's explicit action.</summary>
    Task<AgentAccountCommandResult> SignInAsync(string providerId, CancellationToken cancellationToken);

    /// <summary>Signs out the official runtime globally; the user must explicitly confirm its scope.</summary>
    Task<AgentAccountCommandResult> SignOutAsync(
        string providerId, bool userConfirmedGlobalSignOut, CancellationToken cancellationToken);
}
