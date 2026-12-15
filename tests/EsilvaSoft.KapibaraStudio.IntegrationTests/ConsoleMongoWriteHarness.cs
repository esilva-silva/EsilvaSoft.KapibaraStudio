using System.Diagnostics;
using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Infrastructure;
using MongoDB.Bson;
using MongoDB.Driver;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests;

internal sealed class ConsoleMongoWriteHarness(
    MongoAgentWriteSource source,
    ConnectionProfile profile,
    MongoClient admin,
    Func<string?, ConnectionProfile> profileFor)
{
    internal const string WriteDatabase = "writedb";
    internal const string WriteItems = "items";
    internal const string WriteAppName = "slop-agent-write";
    internal const int WriteMaxTimeMs = 5_000;

    public MongoAgentWriteSource Source { get; } = source;
    public ConnectionProfile Profile { get; } = profile;
    public MongoClient Admin { get; } = admin;
    public IMongoCollection<BsonDocument> Items { get; } =
        admin.GetDatabase(WriteDatabase).GetCollection<BsonDocument>(WriteItems);

    private Guid Generation => Profile.SourceGenerationId!.Value;

    public ConsoleMongoWriteHarness WithUser(string user) => new(Source, profileFor(user), Admin, profileFor);

    // Stands in for the registry: a consumed approval is the only way the contract lets a write through.
    public static AgentMongoWriteApproval NewApproval() =>
        new(Guid.NewGuid(), Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(32)));

    public Task<AgentMongoWriteSnapshot> PreviewAsync(string idEjson) =>
        Source.ReadTargetAsync(Profile, new(AgentMongoWriteTargetKind.Document, WriteDatabase, WriteItems, idEjson,
            null, WriteMaxTimeMs) { SourceGenerationId = Generation }, default);

    public Task<AgentMongoWriteResult> InsertAsync(string documentEjson, string collection = WriteItems) =>
        Source.InsertOneAsync(Profile, new(WriteDatabase, collection, documentEjson, WriteMaxTimeMs)
        {
            SourceGenerationId = Generation, Approval = NewApproval()
        }, default);

    public Task<AgentMongoWriteResult> UpdateAsync(string idEjson, string updateEjson, AgentMongoWriteSnapshot preview,
        CancellationToken cancellationToken = default) =>
        Source.UpdateOneAsync(Profile, new(WriteDatabase, WriteItems, idEjson, updateEjson,
            preview.StateHash ?? new string('0', 64), WriteMaxTimeMs)
        {
            SourceGenerationId = Generation, Approval = NewApproval(), ExpectedStateEjson = preview.StateEjson
        }, cancellationToken);

    public Task<AgentMongoWriteResult> DeleteAsync(string idEjson, AgentMongoWriteSnapshot preview) =>
        Source.DeleteOneAsync(Profile, new(WriteDatabase, WriteItems, idEjson,
            preview.StateHash ?? new string('0', 64), WriteMaxTimeMs)
        {
            SourceGenerationId = Generation, Approval = NewApproval(), ExpectedStateEjson = preview.StateEjson
        }, default);

    public Task<AgentMongoWriteResult> CreateIndexAsync(string keysEjson, string? name, bool unique = false) =>
        Source.CreateIndexAsync(Profile, new(WriteDatabase, WriteItems, keysEjson, name, unique, false, WriteMaxTimeMs)
        {
            SourceGenerationId = Generation, Approval = NewApproval()
        }, default);

    public Task<AgentMongoWriteResult> DropIndexAsync(string name, string expectedHash) =>
        Source.DropIndexAsync(Profile, new(WriteDatabase, WriteItems, name, expectedHash, WriteMaxTimeMs)
        {
            SourceGenerationId = Generation, Approval = NewApproval()
        }, default);

    public async Task<BsonDocument?> RawAsync(BsonValue id) =>
        await Items.Find(new BsonDocument("_id", id)).FirstOrDefaultAsync();

    // failCommand scoped to the source's appName, so the test's own admin commands are never affected.
    public Task<BsonDocument> FailOnceAsync(string command, BsonDocument data)
    {
        data["failCommands"] = new BsonArray { command };
        data["appName"] = WriteAppName;
        return Admin.GetDatabase("admin").RunCommandAsync<BsonDocument>(new BsonDocument
        {
            { "configureFailPoint", "failCommand" }, { "mode", new BsonDocument("times", 1) }, { "data", data }
        });
    }
}
