using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.Desktop.Agents;

/// <summary>Static UI metadata and read-scope preview for one official provider.</summary>
public interface IAgentCliAccountPresentationHandler
{
    string ProviderId { get; }
    AgentCliProviderProfile Profile { get; }
    AgentCliReadScope DescribeReadScope(string? candidateWorkspace);
}
