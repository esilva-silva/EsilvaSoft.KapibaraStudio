namespace EsilvaSoft.KapibaraStudio.Application.Agents;


/// <summary>Effective authentication method reported by the official runtime.</summary>
public enum AgentAccountAuthState
{
    /// <summary>Account status has not been queried or the runtime is not usable.</summary>
    NotChecked,
    Subscription,
    SignedOut,
    /// <summary>Per-use API billing is active; subscription account operations must reject it.</summary>
    ApiKey,
    ApiKeyHelper,
    EnvironmentToken,
    CloudProvider,
    BlockedEnvironment,
    UnsupportedMethod,
    Unreadable,
}
