using System.Text;
using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class StubFindSource : IAgentMongoFindSource
{
    public int Calls { get; private set; }
    public AgentMongoFindQuery? LastQuery { get; private set; }
    public AgentMongoFindByIdQuery? LastByIdQuery { get; private set; }
    public AgentMongoFindPage Page { get; init; } = new([], false, false, true, false);
    public Func<CancellationToken, Task<AgentMongoFindPage>>? FindHandler { get; init; }
    public CancellationToken LastCancellationToken { get; private set; }

    public Task<AgentMongoFindPage> FindAsync(ConnectionProfile profile, AgentMongoFindQuery query,
        CancellationToken cancellationToken)
    {
        Calls++;
        LastQuery = query;
        LastCancellationToken = cancellationToken;
        return FindHandler is null ? Task.FromResult(Page) : FindHandler(cancellationToken);
    }

    public Task<AgentMongoFindPage> FindByIdAsync(ConnectionProfile profile, AgentMongoFindByIdQuery query,
        CancellationToken cancellationToken)
    {
        Calls++;
        LastByIdQuery = query;
        return Task.FromResult(Page);
    }
}
