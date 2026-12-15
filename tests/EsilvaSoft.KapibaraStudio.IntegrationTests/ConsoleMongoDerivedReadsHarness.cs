using System.Text;
using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Infrastructure;
using MongoDB.Bson;
using MongoDB.Driver;
using static EsilvaSoft.KapibaraStudio.IntegrationTests.ConsoleMongoDerivedReadsSupport;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests;

internal sealed class ConsoleMongoDerivedReadsHarness(
    AgentToolRegistry registry,
    AgentPrincipal principal,
    ConnectionProfile profile,
    Guid sessionId,
    ConsoleMongoCountingDerivedSources sources,
    ConsoleMongoExactSchemaConsent consent,
    IAgentAuditRepository ledger,
    string serverUri,
    string database)
{
    public ConsoleMongoCountingDerivedSources Sources { get; } = sources;
    public ConsoleMongoExactSchemaConsent Consent { get; } = consent;
    public string ServerUri { get; } = serverUri;
    public string Database { get; } = database;

    // A fresh turn per call keeps the per-turn quota out of the way; the session grant still applies.
    public Task<AgentToolInvocationResult> InvokeAsync(string tool, AgentOutputDataScope scope, string arguments) =>
        registry.InvokeAsync(principal, new AgentInvocationContext(null, null, sessionId, Guid.NewGuid()),
            AgentOutputDestination.Local(), scope, tool, arguments);

    public string Args(string collection, string? database = null, string? filterEjson = null,
        string? projectionEjson = null, string? sortEjson = null, string? idEjson = null, string? field = null,
        int? limit = null, int? sampleSize = null, int? maximumValues = null, int? maxTimeMs = null)
    {
        var arguments = new Dictionary<string, object>(StringComparer.Ordinal)
        {
            ["connectionId"] = profile.Id,
            ["database"] = database ?? Database,
            ["collection"] = collection
        };
        if (filterEjson is not null) arguments["filterEjson"] = filterEjson;
        if (projectionEjson is not null) arguments["projectionEjson"] = projectionEjson;
        if (sortEjson is not null) arguments["sortEjson"] = sortEjson;
        if (idEjson is not null) arguments["idEjson"] = idEjson;
        if (field is not null) arguments["field"] = field;
        if (limit is not null) arguments["limit"] = limit;
        if (sampleSize is not null) arguments["sampleSize"] = sampleSize;
        if (maximumValues is not null) arguments["maximumValues"] = maximumValues;
        if (maxTimeMs is not null) arguments["maxTimeMs"] = maxTimeMs;
        return JsonSerializer.Serialize(arguments);
    }

    public async Task<IReadOnlyDictionary<BsonValue, BsonDocument>> ReadAllAsync(string collection)
    {
        using var client = new MongoClient(ServerUri);
        var documents = await client.GetDatabase(Database).GetCollection<BsonDocument>(collection)
            .Find(new BsonDocument()).ToListAsync();
        return documents.ToDictionary(document => document["_id"]);
    }

    // Every intent has a terminal outcome and nothing from the documents or connection reached the ledger.
    public async Task AssertLedgerCleanAsync()
    {
        Assert.That(await ledger.GetPendingAsync(), Is.Empty);
        var persisted = JsonSerializer.Serialize(await ledger.GetRecentAsync(500));
        Assert.That(persisted, Does.Not.Contain(SecretCanary).And.Not.Contain(ServerUri)
            .And.Not.Contain("9007199254740993").And.Not.Contain(ExplainCanary).And.Not.Contain("text-id")
            .And.Not.Contain("sleep(").And.Not.Contain("dropDatabase"));
    }
}
