using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;

/// <summary>Literal, bounded distinct-values read after explicit agent authorization.</summary>
public interface IAgentMongoDistinctSource
{
    Task<AgentMongoDistinctPage> DistinctAsync(ConnectionProfile profile, AgentMongoDistinctQuery query,
        CancellationToken cancellationToken);
}
