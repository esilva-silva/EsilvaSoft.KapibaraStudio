namespace EsilvaSoft.KapibaraStudio.Application.Agents;

/// <summary>Installation of the runtime responsible for the provider's official account.</summary>
public enum AgentAccountInstallState
{
    Installed,
    NotFound,
    /// <summary>Only an unsupported shim or script was found; the native executable is required.</summary>
    UnsupportedExecutable,
    VersionTooLow,
    VersionUnreadable,
    TimedOut,
    CheckFailed,
    InvalidPath,
    NotExecutable,
}
