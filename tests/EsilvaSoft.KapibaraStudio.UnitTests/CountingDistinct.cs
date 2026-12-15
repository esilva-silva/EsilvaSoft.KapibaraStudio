using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Application.Agents.Broker;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Infrastructure;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class CountingDistinct : IAgentMongoDistinctSource
{
    public int Calls { get; private set; }
    public AgentMongoDistinctQuery? LastQuery { get; private set; }
    public AgentMongoDistinctPage Page { get; set; } = new([], false, true, false);
    public Func<CancellationToken, Task<AgentMongoDistinctPage>>? Handler { get; set; }

    public Task<AgentMongoDistinctPage> DistinctAsync(ConnectionProfile profile, AgentMongoDistinctQuery query,
        CancellationToken cancellationToken)
    {
        Calls++;
        LastQuery = query;
        return Handler?.Invoke(cancellationToken) ?? Task.FromResult(Page);
    }
}
