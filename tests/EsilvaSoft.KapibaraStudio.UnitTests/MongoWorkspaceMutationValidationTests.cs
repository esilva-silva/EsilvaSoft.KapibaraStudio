using EsilvaSoft.KapibaraStudio.Infrastructure;
using EsilvaSoft.KapibaraStudio.Core;
using MongoDB.Driver;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

[TestFixture]
public sealed class MongoWorkspaceMutationValidationTests
{
    private readonly RefusingMongoDatabaseExportFileAccess _files = new();
    private readonly MongoWorkspaceMutationValidationTestRefusingMongoClientPool _clients = new();

    [TearDown]
    public void NoFileRequestsWereMade()
    {
        Assert.That(_files.Calls, Is.Zero);
        Assert.That(_clients.Requests, Is.Zero);
    }

    [Test]
    public void MissingFilePortFailsClosed() => Assert.Throws<ArgumentNullException>(() => new MongoWorkspaceService(null!));

    [TestCase(nameof(MongoWorkspaceService.InsertAsync))]
    [TestCase(nameof(MongoWorkspaceService.InsertManyAsync))]
    [TestCase(nameof(MongoWorkspaceService.ReplaceAsync))]
    [TestCase(nameof(MongoWorkspaceService.UpdateAsync))]
    [TestCase(nameof(MongoWorkspaceService.FindAndModifyAsync))]
    [TestCase(nameof(MongoWorkspaceService.DeleteAsync))]
    [TestCase(nameof(MongoWorkspaceService.DeleteManyAsync))]
    [TestCase(nameof(MongoWorkspaceService.CreateIndexAsync))]
    [TestCase(nameof(MongoWorkspaceService.SetIndexVisibilityAsync))]
    [TestCase(nameof(MongoWorkspaceService.DropIndexAsync))]
    public void ReadOnlyWritesAreRefusedBeforeResolvingTheEnvironment(string operation)
    {
        var host = new MemoryHost();
        var service = new MongoWorkspaceService(_files, clients: _clients, hostEnvironment: host);
        var profile = ConnectionProfile.Create("Leitura", "mongodb://host", isReadOnly: true);
        const string filter = """{"_id":1}""";
        var update = new DocumentUpdateRequest("db", "col", filter, """{"$set":{"ativo":true}}""");

        Assert.ThrowsAsync<InvalidOperationException>(() => operation switch
        {
            nameof(service.InsertAsync) => service.InsertAsync(profile, "db", "col", filter),
            nameof(service.InsertManyAsync) => service.InsertManyAsync(profile, new("db", "col", "[{}]")),
            nameof(service.ReplaceAsync) => service.ReplaceAsync(profile, "db", "col", filter, "{}"),
            nameof(service.UpdateAsync) => service.UpdateAsync(profile, update),
            nameof(service.FindAndModifyAsync) => service.FindAndModifyAsync(profile, update),
            nameof(service.DeleteAsync) => service.DeleteAsync(profile, "db", "col", filter),
            nameof(service.DeleteManyAsync) => service.DeleteManyAsync(profile, "db", "col", filter),
            nameof(service.CreateIndexAsync) => service.CreateIndexAsync(profile, new("db", "col", """{"a":1}""")),
            nameof(service.SetIndexVisibilityAsync) => service.SetIndexVisibilityAsync(profile, new("db", "col", "a_1", "a_1", true)),
            nameof(service.DropIndexAsync) => service.DropIndexAsync(profile, new("db", "col", "a_1")),
            _ => throw new ArgumentOutOfRangeException(nameof(operation))
        });
        Assert.That(host.Captures, Is.Zero);
    }

    [TestCase(" ", "a_1")]
    [TestCase("col", "")]
    [TestCase("col", "A_1")]
    public void InvalidIndexTargetOrConfirmationDoesNotResolveTheEnvironment(string collection, string confirmation)
    {
        var host = new MemoryHost();
        var service = new MongoWorkspaceService(_files, clients: _clients, hostEnvironment: host);
        var profile = ConnectionProfile.Create("Local", "mongodb://host");
        var request = new IndexVisibilityRequest("db", collection, "a_1", confirmation, true);

        Assert.ThrowsAsync<ArgumentException>(() => service.SetIndexVisibilityAsync(profile, request));
        Assert.That(host.Captures, Is.Zero);
    }

    [Test]
    public void BlankDocumentTargetDoesNotResolveTheEnvironment()
    {
        var host = new MemoryHost();
        var service = new MongoWorkspaceService(_files, clients: _clients, hostEnvironment: host);
        var profile = ConnectionProfile.Create("Local", "mongodb://host");

        Assert.ThrowsAsync<ArgumentException>(() => service.DeleteAsync(profile, "db", " ", """{"_id":1}"""));
        Assert.That(host.Captures, Is.Zero);
    }

    [Test]
    public void DeleteManyWithEmptyFilterFailsBeforeOpeningConnection()
    {
        var profile = ConnectionProfile.Create("Local", "mongodb://localhost:27017");
        var service = CreateService();

        Assert.That(
            Assert.ThrowsAsync<ArgumentException>(() => service.DeleteManyAsync(profile, "catalogo", "clientes", "{}")),
            Is.Not.Null);
    }

    [Test]
    public void DeleteManyOnReadOnlyProfileFailsBeforeOpeningConnection()
    {
        var profile = ConnectionProfile.Create("Leitura", "mongodb://localhost:27017", isReadOnly: true);
        var service = CreateService();

        Assert.That(
            Assert.ThrowsAsync<InvalidOperationException>(() => service.DeleteManyAsync(profile, "catalogo", "clientes", "{ \"ativo\": true }")),
            Is.Not.Null);
    }

    [Test]
    public void CollectionStatsWithBlankCollectionFailsBeforeOpeningConnection()
    {
        var profile = ConnectionProfile.Create("Local", "mongodb://localhost:27017");
        var service = CreateService();

        Assert.That(
            Assert.ThrowsAsync<ArgumentException>(() => service.GetCollectionStatsAsync(profile, "catalogo", " ")),
            Is.Not.Null);
    }

    [Test]
    public void RenameCollectionOnReadOnlyProfileFailsBeforeOpeningConnection()
    {
        var profile = ConnectionProfile.Create("Leitura", "mongodb://localhost:27017", isReadOnly: true);
        var service = CreateService();

        Assert.That(
            Assert.ThrowsAsync<InvalidOperationException>(() => service.RenameCollectionAsync(profile, new CollectionRenameRequest("catalogo", "clientes", "clientes_antigos"))),
            Is.Not.Null);
    }

    [Test]
    public void DropCollectionOnReadOnlyProfileFailsBeforeOpeningConnection()
    {
        var profile = ConnectionProfile.Create("Leitura", "mongodb://localhost:27017", isReadOnly: true);
        var service = CreateService();

        Assert.That(
            Assert.ThrowsAsync<InvalidOperationException>(() => service.DropCollectionAsync(profile, new CollectionDropRequest("catalogo", "clientes", "clientes"))),
            Is.Not.Null);
    }

    [Test]
    public void DropDatabaseOnReadOnlyProfileFailsBeforeOpeningConnection()
    {
        var profile = ConnectionProfile.Create("Leitura", "mongodb://localhost:27017", isReadOnly: true);
        var service = CreateService();

        Assert.That(
            Assert.ThrowsAsync<InvalidOperationException>(() => service.DropDatabaseAsync(profile, new DatabaseDropRequest("catalogo", "catalogo"))),
            Is.Not.Null);
    }

    private MongoWorkspaceService CreateService() => new(_files, clients: _clients);
}
