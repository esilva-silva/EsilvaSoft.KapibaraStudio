using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Application.Agents.Broker;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Infrastructure;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class CountingExplain : IAgentMongoExplainSource
{
    public const string Plan = "{\"stage\":\"IXSCAN\",\"indexName\":\"safe-index\"}";
    public int Calls { get; private set; }
    public AgentMongoFindQuery? LastQuery { get; private set; }
    public Action? OnDispatch { get; set; }
    public Task<AgentMongoExplainResult> ExplainAsync(ConnectionProfile profile, AgentMongoFindQuery query,
        CancellationToken cancellationToken)
    {
        Calls++;
        LastQuery = query;
        OnDispatch?.Invoke();
        return Task.FromResult(new AgentMongoExplainResult(Plan, true, false));
    }
}
