using System.Text;
using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class StubCountSource : IAgentMongoCountSource
{
    public int Calls { get; private set; }
    public AgentMongoCountQuery? LastQuery { get; private set; }
    public CancellationToken LastCancellationToken { get; private set; }
    public AgentMongoCountResult Result { get; init; } = new("{\"$numberLong\":\"0\"}", true);
    public Func<CancellationToken, Task<AgentMongoCountResult>>? Handler { get; init; }

    public Task<AgentMongoCountResult> CountAsync(ConnectionProfile profile, AgentMongoCountQuery query,
        CancellationToken cancellationToken)
    {
        Calls++;
        LastQuery = query;
        LastCancellationToken = cancellationToken;
        if (Handler is not null) return Handler(cancellationToken);
        return Task.FromResult(Result);
    }
}
