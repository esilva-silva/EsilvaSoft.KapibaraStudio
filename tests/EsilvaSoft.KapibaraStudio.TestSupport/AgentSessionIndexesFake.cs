using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Application.Agents.Broker;
using EsilvaSoft.KapibaraStudio.Application.SchemaLearning;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;


namespace EsilvaSoft.KapibaraStudio.Testing;

internal sealed class AgentSessionIndexesFake : IAgentMongoIndexSource
{
    public Task<AgentMongoSearchIndexPage> GetSearchIndexesAsync(ConnectionProfile profile, string database,
        string collection, TimeSpan maximumExecutionTime, CancellationToken cancellationToken) =>
        Task.FromResult(new AgentMongoSearchIndexPage([new("search_items", "search", "READY", true, ["title"])], false, true));
    public Task<AgentMongoIndexPage> GetIndexesAsync(ConnectionProfile profile, string database, string collection,
        TimeSpan maximumExecutionTime, CancellationToken cancellationToken) =>
        Task.FromResult(new AgentMongoIndexPage(
        [
            new AgentMongoIndexSummary("_id_", ["_id"], false, false, false) { KeyDirections = ["1"] },
            new AgentMongoIndexSummary("ttl_created", ["createdAt"], false, false, false)
            {
                KeyDirections = ["-1"], TtlSeconds = 3600, PartialFilterFields = ["status"]
            }
        ], false, true));
}
