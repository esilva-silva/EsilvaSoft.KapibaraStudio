namespace EsilvaSoft.KapibaraStudio.Application.Agents;


/// <summary>Official interactive CLI account commands; no token, credential or output is exposed.</summary>
public interface ICopilotAccountCommands
{
    bool IsCliInstalled();
    CopilotCliAvailability ProbeCli() => IsCliInstalled() ? CopilotCliAvailability.Available : CopilotCliAvailability.NotFound;
    Task<CopilotAccountCommandState> RunVisibleAsync(string action, CancellationToken cancellationToken);
}
