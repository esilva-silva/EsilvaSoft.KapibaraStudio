namespace EsilvaSoft.KapibaraStudio.Application.Agents;


/// <summary>
/// Safe account classification, separate from model availability. Only allowlisted version/tier tokens and the name
/// of a blocking source are returned, never tokens, identity, credentials or raw process output. The validated
/// executable path is local settings data; it must never become provider/chat context. A successful authentication
/// classification does not grant capabilities or imply that a model is available.
/// </summary>
public sealed record AgentAccountStatus(
    AgentAccountInstallState Install,
    string? Version,
    AgentAccountAuthState Auth,
    string? SubscriptionTier = null,
    string? BlockingSource = null,
    string? ExecutablePath = null,
    DateTimeOffset? CheckedAtUtc = null)
{
    public bool IsBlockedMethod => Auth is AgentAccountAuthState.ApiKey or AgentAccountAuthState.ApiKeyHelper or
        AgentAccountAuthState.EnvironmentToken or AgentAccountAuthState.CloudProvider or AgentAccountAuthState.BlockedEnvironment or
        AgentAccountAuthState.UnsupportedMethod;
}
