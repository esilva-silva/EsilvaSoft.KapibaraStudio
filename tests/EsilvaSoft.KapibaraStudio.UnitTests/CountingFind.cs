using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Application.Agents.Broker;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Infrastructure;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class CountingFind : IAgentMongoFindSource
{
    public int Calls { get; private set; }
    public int GeneralFindCalls { get; private set; }
    public int ByIdCalls { get; private set; }
    public AgentMongoFindQuery? LastQuery { get; private set; }
    public AgentMongoFindByIdQuery? LastByIdQuery { get; private set; }
    public IReadOnlyList<string> Documents { get; init; } = [];
    public Func<ConnectionProfile, AgentMongoFindByIdQuery, CancellationToken, Task<AgentMongoFindPage>>? ByIdHandler { get; set; }

    public Task<AgentMongoFindPage> FindAsync(ConnectionProfile profile, AgentMongoFindQuery query,
        CancellationToken cancellationToken)
    {
        Calls++;
        GeneralFindCalls++;
        LastQuery = query;
        return Task.FromResult(new AgentMongoFindPage(Documents, false, false, true, false));
    }

    public Task<AgentMongoFindPage> FindByIdAsync(ConnectionProfile profile, AgentMongoFindByIdQuery query,
        CancellationToken cancellationToken)
    {
        Calls++;
        ByIdCalls++;
        LastByIdQuery = query;
        return ByIdHandler?.Invoke(profile, query, cancellationToken) ??
            Task.FromResult(new AgentMongoFindPage(Documents, false, false, true, false));
    }
}
