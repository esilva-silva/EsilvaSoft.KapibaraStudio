namespace EsilvaSoft.KapibaraStudio.Application.Agents;


public enum ClaudeCodeAccountCommandState
{
    Completed,
    StillRunning,
    ExecutableUnavailable,
    NoVisibleTerminal,
    StartFailed,
    CommandFailed,
}
