namespace EsilvaSoft.KapibaraStudio.Desktop.Agents;


/// <summary>
/// I/O-free presentation metadata and workspace read-scope preview for official CLI providers. Account commands
/// belong to the Application-layer IAgentAccountManager contract; describing these values never starts a process.
/// </summary>
public interface IAgentCliAccountPresentation
{
    /// <summary>Profile of a CLI-delegated provider, or null when the provider is not managed here.</summary>
    AgentCliProviderProfile? Describe(string providerId);

    /// <summary>Preview of the working directory and read policy for the workspace captured by the UI.</summary>
    AgentCliReadScope DescribeReadScope(string providerId, string? candidateWorkspace);
}