namespace EsilvaSoft.KapibaraStudio.Application.Agents;


public enum AgentAccountCommandOutcome
{
    /// <summary>The official flow finished; its effective outcome is determined by the account status read afterwards.</summary>
    Completed,
    /// <summary>The official flow is still running; only its current account status has been read.</summary>
    StillRunning,
    /// <summary>The official command failed; its raw output is intentionally not exposed.</summary>
    CommandFailed,
    ExecutableUnavailable,
    /// <summary>No visible terminal is available; the user must run the official command manually.</summary>
    NoVisibleTerminal,
    StartFailed,
}
