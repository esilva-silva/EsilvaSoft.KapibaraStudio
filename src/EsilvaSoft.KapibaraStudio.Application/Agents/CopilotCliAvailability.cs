namespace EsilvaSoft.KapibaraStudio.Application.Agents;

/// <summary>Only-read CLI discovery; no path, process output or account data is returned.</summary>
public enum CopilotCliAvailability
{
    Available, NotFound, InvalidPath, UnsupportedExecutable, NotExecutable, ProbeFailed,
}
