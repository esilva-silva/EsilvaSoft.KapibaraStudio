using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Infrastructure;
using EsilvaSoft.KapibaraStudio.SystemAdapters;
using MongoDB.Bson;
using MongoDB.Driver;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests;

[TestFixture]
[Category("MongoReal")]
public sealed class AuthenticatedMongoMetadataTests
{
    private static readonly string[] InitialIndexes = ["_id_"];
    private static readonly string[] ExpectedIndexes = ["_id_", "rank_1"];
    private static readonly int[] OpenRanks = [1, 3];

    [Test, Explicit("Requires a fresh loopback-only f05lab replica set with disposable SCRAM accounts.")]
    public async Task WorkspaceEnforcesServerRolesForQueriesAndMetadata()
    {
        const string database = "f05fixture";
        const string collection = "metadata_orders";
        const string view = "metadata_summary";
        var reader = FixtureProfile("READER", database);
        var writer = FixtureProfile("WRITER", database);
        var maintainer = FixtureProfile("MAINTAINER", database);

        using var folder = new SyntheticDirectory();
        using var repository = new LiteDbConnectionProfileRepository(Path.Combine(folder.Path, "workspace.db"));
        using var pool = new MongoClientPool();
        var mongo = new MongoWorkspaceService(new LocalMongoDatabaseExportFileAccess(), clients: pool);
        var workspace = new WorkspaceService(repository, repository, repository, repository, repository, mongo,
            new MemoryTextFiles(), new SessionConnectionSecretStore());

        ExpectUnauthorized(() => workspace.CreateCollectionAsync(reader, new(database, collection)));
        await workspace.CreateCollectionAsync(writer, new(database, collection));
        await workspace.InsertManyAsync(writer, new(database, collection,
            """[{"_id":1,"state":"open","rank":3},{"_id":2,"state":"open","rank":1},{"_id":3,"state":"closed","rank":0}]"""));

        var index = new IndexCreateRequest(database, collection, """{"rank":1}""", "rank_1");
        ExpectUnauthorized(() => workspace.CreateIndexAsync(reader, index));
        Assert.That((await workspace.GetIndexesAsync(reader, database, collection)).Select(value => BsonDocument.Parse(value)["name"].AsString),
            Is.EquivalentTo(InitialIndexes));
        Assert.That(await workspace.CreateIndexAsync(writer, index), Is.EqualTo("rank_1"));
        Assert.That((await workspace.GetIndexesAsync(reader, database, collection)).Select(value => BsonDocument.Parse(value)["name"].AsString),
            Is.EquivalentTo(ExpectedIndexes));

        const string open = """{"state":"open"}""";
        var query = new MongoQuery(database, collection, open, """{"_id":0,"rank":1}""", """{"rank":1}""", Limit: 1);
        var first = await workspace.QueryAsync(reader, query);
        var second = await workspace.QueryAsync(reader, query with { Skip = 1 });
        Assert.That(BsonDocument.Parse(first.Documents.Single()), Is.EqualTo(new BsonDocument("rank", 1)));
        Assert.That(BsonDocument.Parse(second.Documents.Single()), Is.EqualTo(new BsonDocument("rank", 3)));
        Assert.That((await workspace.CountDocumentsAsync(reader, new(database, collection, open))).Count, Is.EqualTo(2));
        Assert.That((await workspace.GetDistinctValuesAsync(reader, new(database, collection, "rank", open))).Values
            .Select(value => BsonDocument.Parse("{\"rank\":" + value + "}")["rank"].ToInt32()), Is.EquivalentTo(OpenRanks));

        var summary = new CollectionCreateRequest(database, view, ViewOn: collection, ViewPipelineJson: """[{"$match":{"state":"open"}}]""");
        ExpectUnauthorized(() => workspace.CreateCollectionAsync(reader, summary));
        await workspace.CreateCollectionAsync(writer, summary);
        Assert.That(BsonDocument.Parse(await workspace.GetCollectionDefinitionAsync(reader, database, view))["type"].AsString, Is.EqualTo("view"));
        Assert.That((await workspace.QueryAsync(reader, new(database, view))).Documents.Count, Is.EqualTo(2));
        var update = new ViewUpdateRequest(database, view, """[{"$match":{"state":"closed"}}]""", view);
        ExpectUnauthorized(() => workspace.UpdateViewAsync(writer, update));
        await workspace.UpdateViewAsync(maintainer, update);
        var definition = BsonDocument.Parse(await workspace.GetCollectionDefinitionAsync(reader, database, view));
        Assert.That(definition["options"]["viewOn"].AsString, Is.EqualTo(collection));
        Assert.That(BsonDocument.Parse((await workspace.QueryAsync(reader, new(database, view))).Documents.Single())["_id"].ToInt32(), Is.EqualTo(3));

        var validator = new CollectionValidationRequest(database, collection,
            """{"$jsonSchema":{"required":["state"],"properties":{"state":{"bsonType":"string"}}}}""",
            CollectionValidationLevel.Strict, CollectionValidationAction.Error, collection);
        var writerPreview = await CapturePreflightAsync(workspace, writer, database, collection);
        ExpectUnauthorized(() => workspace.ConfigureCollectionValidationAsync(writer, validator with { Preflight = writerPreview }));
        Assert.That(BsonDocument.Parse((await workspace.GetCollectionValidationAsync(reader, database, collection)).ValidatorJson), Is.Empty);
        await workspace.ConfigureCollectionValidationAsync(maintainer, validator with
        {
            Preflight = await CapturePreflightAsync(workspace, maintainer, database, collection)
        });
        var observed = await workspace.GetCollectionValidationAsync(reader, database, collection);
        Assert.That(BsonDocument.Parse(observed.ValidatorJson), Is.EqualTo(BsonDocument.Parse(validator.ValidatorJson)));
        Assert.That(observed.ValidationLevel, Is.EqualTo(CollectionValidationLevel.Strict));
        Assert.That(observed.ValidationAction, Is.EqualTo(CollectionValidationAction.Error));
        var rejected = Assert.ThrowsAsync<MongoWriteException>(async () => await workspace.InsertAsync(writer, database, collection, """{"_id":4,"state":5}"""));
        Assert.That(rejected!.WriteError.Code, Is.EqualTo(121));
        Assert.That((await workspace.QueryAsync(reader, new(database, collection))).Documents.Count, Is.EqualTo(3));
        TestContext.Progress.WriteLine("MongoDB SCRAM: collection/index/view grants, pagination/projection/sort/count/distinct and validator rejection verified.");
    }

    private static async Task<CollectionMaintenancePreflight> CapturePreflightAsync(WorkspaceService workspace,
        ConnectionProfile profile, string database, string collection) => new(database, collection,
            await workspace.GetTopologyAsync(profile), await workspace.GetCollectionDefinitionAsync(profile, database, collection),
            await workspace.GetCollectionStatsAsync(profile, database, collection),
            await workspace.GetCollectionValidationAsync(profile, database, collection),
            CollectionMaintenancePreflight.ExpectedSource, DateTimeOffset.UtcNow);

    private static void ExpectUnauthorized(Func<Task> action)
    {
        var failure = Assert.ThrowsAsync<MongoCommandException>(async () => await action());
        Assert.That(failure!.Code, Is.EqualTo(13));
    }

    private static ConnectionProfile FixtureProfile(string role, string database)
    {
        var uri = Environment.GetEnvironmentVariable("KAPIBARA_F05_REPLICA_" + role);
        if (string.IsNullOrWhiteSpace(uri)) Assert.Ignore("Run the disposable F05 replica set.");
        var parsed = MongoUrl.Create(uri!);
        Assert.That(parsed.DatabaseName, Is.EqualTo(database));
        Assert.That(parsed.ReplicaSetName, Is.EqualTo("f05lab"));
        Assert.That(parsed.Servers.Count(), Is.EqualTo(3));
        Assert.That(parsed.Servers.All(server => server.Host == "localhost"), Is.True);
        return ConnectionProfile.Create("F05 " + role, uri!, database);
    }
}
