using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Testing;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class FindSource : IAgentMongoIndexSource
{
    public int Calls { get; private set; }
    public Task<AgentMongoIndexPage> GetIndexesAsync(ConnectionProfile profile, string database, string collection,
        TimeSpan maximumExecutionTime, CancellationToken token)
    {
        Calls++;
        return Task.FromResult(new AgentMongoIndexPage([], false, true));
    }

}
