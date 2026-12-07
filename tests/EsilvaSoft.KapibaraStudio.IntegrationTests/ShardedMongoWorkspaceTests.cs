using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Infrastructure;
using EsilvaSoft.KapibaraStudio.SystemAdapters;
using MongoDB.Bson;
using MongoDB.Driver;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests;

[TestFixture, Category("MongoReal")]
public sealed class ShardedMongoWorkspaceTests
{
    private const string Database = "f05sharded";

    [Test, Explicit("Requires the fresh loopback-only F05 sharded fixture.")]
    public Task WorkspaceRoutesReadsAndGuardedWritesThroughMongos()
    {
        var anonymous = FixtureProfile("URI", username: null);
        return VerifyWorkspaceAsync(anonymous, anonymous);
    }

    [Test, Explicit("Requires the fresh loopback-only F05 sharded SCRAM fixture.")]
    public Task WorkspaceEnforcesScramRolesThroughMongos()
    {
        var anonymous = FixtureProfile("URI", username: null);
        var reader = FixtureProfile("READER", "f05reader");
        var writer = FixtureProfile("WRITER", "f05writer");
        var endpoint = MongoUrl.Create(anonymous.ConnectionString).Servers.Single();
        Assert.That(MongoUrl.Create(reader.ConnectionString).Servers.Single(), Is.EqualTo(endpoint));
        Assert.That(MongoUrl.Create(writer.ConnectionString).Servers.Single(), Is.EqualTo(endpoint));
        return VerifyWorkspaceAsync(reader, writer, anonymous);
    }

    private static async Task VerifyWorkspaceAsync(ConnectionProfile reader, ConnectionProfile writer,
        ConnectionProfile? anonymous = null)
    {
        const string collection = "orders";
        using var folder = new SyntheticDirectory();
        using var repository = new LiteDbConnectionProfileRepository(Path.Combine(folder.Path, "workspace.db"));
        using var pool = new MongoClientPool();
        var mongo = new MongoWorkspaceService(new LocalMongoDatabaseExportFileAccess(), clients: pool);
        var explorer = new ExplorerMetadataService(mongo);
        var workspace = new WorkspaceService(repository, repository, repository, repository, repository, mongo,
            new MemoryTextFiles(), new SessionConnectionSecretStore(), explorer: explorer);

        var topology = await explorer.GetTopologyAsync(reader);
        Assert.Multiple(() =>
        {
            Assert.That(topology.Kind, Is.EqualTo("Mongos / Sharded"));
            Assert.That(topology.ReplicaSet, Is.Null);
            Assert.That(topology.Instances.Any(instance => instance.CanSelect), Is.False);
        });
        Assert.That((await explorer.GetIndexesAsync(reader, Database, collection)).Select(index => index.Name), Does.Contain("tenant_1"));

        const string fixture = """{"proof":"f05-20261117","state":"open"}""";
        var query = new MongoQuery(Database, collection, fixture, """{"tenant":1,"amount":1}""", """{"tenant":1}""", Limit: 1);
        var first = BsonDocument.Parse((await workspace.QueryAsync(reader, query)).Documents.Single());
        var second = BsonDocument.Parse((await workspace.QueryAsync(reader, query with { Skip = 1 })).Documents.Single());
        Assert.Multiple(() =>
        {
            Assert.That(first["tenant"].ToInt32(), Is.EqualTo(-1));
            Assert.That(second["tenant"].ToInt32(), Is.EqualTo(1));
            Assert.That(first["amount"].IsInt64, Is.True);
            Assert.That(first["amount"].ToInt64(), Is.EqualTo(9007199254740993L));
            Assert.That(second["amount"].IsInt64, Is.True);
            Assert.That(second["amount"].ToInt64(), Is.EqualTo(9007199254740995L));
            Assert.That(first.Contains("proof"), Is.False);
        });
        Assert.That((await workspace.CountDocumentsAsync(reader, new(Database, collection, fixture))).Count, Is.EqualTo(2));

        const string guard = """{"_id":2,"tenant":1,"amount":{"$numberLong":"9007199254740995"},"state":"open","proof":"f05-20261117"}""";
        const string replacement = """{"_id":2,"tenant":1,"amount":{"$numberLong":"9007199254740995"},"state":"closed","proof":"f05-20261117"}""";
        if (anonymous is not null)
        {
            var unauthenticated = Assert.ThrowsAsync<MongoCommandException>(async () => await workspace.QueryAsync(anonymous, query));
            Assert.That(unauthenticated!.Code, Is.EqualTo(13));
            var readOnly = Assert.ThrowsAsync<MongoCommandException>(async () =>
                await workspace.ReplaceAsync(reader, Database, collection, guard, replacement, useSimpleCollation: true));
            Assert.That(readOnly!.Code, Is.EqualTo(13));
            Assert.That((await workspace.CountDocumentsAsync(reader, new(Database, collection, guard))).Count, Is.EqualTo(1));
            TestContext.Progress.WriteLine("Mongos SCRAM-SHA-256: anonymous query and read-only replacement denied with code 13.");
        }

        Assert.That((await workspace.ReplaceAsync(writer, Database, collection, guard, replacement, useSimpleCollation: true)).ModifiedCount,
            Is.EqualTo(1));
        Assert.That((await workspace.ReplaceAsync(writer, Database, collection, guard, replacement, useSimpleCollation: true)).MatchedCount,
            Is.Zero);
        var updated = BsonDocument.Parse((await workspace.QueryAsync(reader, new(Database, collection,
            """{"_id":2,"tenant":1,"proof":"f05-20261117"}"""))).Documents.Single());
        Assert.That(updated, Is.EqualTo(BsonDocument.Parse(replacement)));
        TestContext.Progress.WriteLine("Mongos: topology, shard-key index, cross-shard pagination and guarded replacement verified.");
    }

    private static ConnectionProfile FixtureProfile(string key, string? username)
    {
        var uri = Environment.GetEnvironmentVariable("KAPIBARA_F05_SHARDED_" + key);
        if (string.IsNullOrWhiteSpace(uri)) Assert.Ignore("Run the disposable F05 sharded fixture.");
        var url = MongoUrl.Create(uri!);
        Assert.That(url.DatabaseName, Is.EqualTo(Database));
        Assert.That(url.Servers.Single().Host, Is.EqualTo("127.0.0.1"));
        Assert.That(url.DirectConnection, Is.Not.True);
        Assert.That(string.Equals(url.Username, username, StringComparison.Ordinal), Is.True, "Unexpected fixture user.");
        if (username is not null) Assert.That(url.AuthenticationMechanism, Is.EqualTo("SCRAM-SHA-256"));
        return ConnectionProfile.Create("F05 mongos " + key, uri!, Database);
    }
}
