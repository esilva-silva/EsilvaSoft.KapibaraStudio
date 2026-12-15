using System.Text;
using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Infrastructure;
using MongoDB.Bson;
using MongoDB.Driver;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests;

// Counts real dispatches to MongoDB; the inner handlers are the production agent sources.
internal sealed class ConsoleMongoCountingDerivedSources(
    MongoAgentFindSource find,
    MongoAgentIndexSource indexes,
    MongoAgentExplainSource explain)
    : IAgentMongoFindSource, IAgentMongoCountSource, IAgentMongoDistinctSource, IAgentMongoIndexSource,
        IAgentMongoExplainSource
{
    private int _calls;
    public int Calls => Volatile.Read(ref _calls);

    private T Count<T>(T operation)
    {
        Interlocked.Increment(ref _calls);
        return operation;
    }

    public Task<AgentMongoFindPage> FindAsync(ConnectionProfile profile, AgentMongoFindQuery query,
        CancellationToken cancellationToken) => Count(find.FindAsync(profile, query, cancellationToken));

    public Task<AgentMongoFindPage> FindByIdAsync(ConnectionProfile profile, AgentMongoFindByIdQuery query,
        CancellationToken cancellationToken) => Count(find.FindByIdAsync(profile, query, cancellationToken));

    public Task<AgentMongoCountResult> CountAsync(ConnectionProfile profile, AgentMongoCountQuery query,
        CancellationToken cancellationToken) => Count(find.CountAsync(profile, query, cancellationToken));

    public Task<AgentMongoDistinctPage> DistinctAsync(ConnectionProfile profile, AgentMongoDistinctQuery query,
        CancellationToken cancellationToken) => Count(find.DistinctAsync(profile, query, cancellationToken));

    public Task<AgentMongoIndexPage> GetIndexesAsync(ConnectionProfile profile, string database,
        string collection, TimeSpan maximumExecutionTime, CancellationToken cancellationToken) =>
        Count(indexes.GetIndexesAsync(profile, database, collection, maximumExecutionTime, cancellationToken));

    public Task<AgentMongoExplainResult> ExplainAsync(ConnectionProfile profile, AgentMongoFindQuery query,
        CancellationToken cancellationToken) => Count(explain.ExplainAsync(profile, query, cancellationToken));
}
