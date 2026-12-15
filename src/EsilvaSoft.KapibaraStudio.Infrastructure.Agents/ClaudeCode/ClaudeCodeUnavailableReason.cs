namespace EsilvaSoft.KapibaraStudio.Infrastructure.Agents.ClaudeCode;


/// <summary>Motivo seguro de indisponibilidade; o nome do membro é o <c>UnavailableCode</c> publicado.</summary>
public enum ClaudeCodeUnavailableReason
{
    None,
    InvalidConfiguration,
    ExecutableNotFound,
    UnsupportedExecutable,
    VersionTooLow,
    VersionUnreadable,
    ProbeTimedOut,
    ProbeFailed,
    NotLoggedIn,
    NonSubscriptionAuthentication,
    BlockedEnvironment,
    AuthStatusUnreadable,
    ModelNotAllowed,
    ModelUnavailableForSubscription,
    NoModelSelected,
}
