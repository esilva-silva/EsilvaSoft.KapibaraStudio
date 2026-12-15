using System.Text;
using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class StubExplainSource : IAgentMongoExplainSource
{
    public AgentMongoExplainResult Result { get; init; } = new("{\"stage\":\"IXSCAN\"}", true, false);
    public Exception? Failure { get; init; }
    public Func<CancellationToken, Task<AgentMongoExplainResult>>? Handler { get; init; }
    public AgentMongoFindQuery? LastQuery { get; private set; }
    public int Calls { get; private set; }
    public Task<AgentMongoExplainResult> ExplainAsync(ConnectionProfile profile,
        AgentMongoFindQuery query, CancellationToken cancellationToken)
    {
        Calls++;
        LastQuery = query;
        if (Handler is { } handler) return handler(cancellationToken);
        if (Failure is { } failure) throw failure;
        return Task.FromResult(Result);
    }
}
