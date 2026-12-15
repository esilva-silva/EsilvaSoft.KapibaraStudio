using System.Text;
using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class StubDistinctSource : IAgentMongoDistinctSource
{
    public int Calls { get; private set; }
    public AgentMongoDistinctQuery? LastQuery { get; private set; }
    public AgentMongoDistinctPage Page { get; init; } = new([], false, true, false);
    public Func<CancellationToken, Task<AgentMongoDistinctPage>>? Handler { get; init; }

    public async Task<AgentMongoDistinctPage> DistinctAsync(ConnectionProfile profile,
        AgentMongoDistinctQuery query, CancellationToken cancellationToken)
    {
        Calls++;
        LastQuery = query;
        return Handler is null ? Page : await Handler(cancellationToken);
    }
}
