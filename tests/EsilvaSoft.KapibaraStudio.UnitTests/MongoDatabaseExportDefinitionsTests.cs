using System.Reflection;
using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Infrastructure;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Driver;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

[TestFixture]
public sealed class MongoDatabaseExportDefinitionsTests
{
    private static readonly string[] ExpectedIndexNames = ["_id_", "title_1"];
    private static readonly string[] ExpectedDocumentReads = ["items"];
    private const string ExpectedServerVersion = "8.0.32";

    [Test]
    public async Task ExportCapturesCollectionOptionsValidationIndexesAndViewsSeparatelyFromDocuments()
    {
        var state = MongoDatabaseExportDefinitionsDatabaseState.Create(ExpectedServerVersion);
        var files = new MongoDatabaseExportDefinitionsMemoryExportFiles();
        var service = CreateService(state, files);
        var profile = ConnectionProfile.Create("Local", "mongodb://localhost:27017");

        var result = await service.ExportDatabaseAsync(profile, new DatabaseExportRequest("source"));
        using var manifest = JsonDocument.Parse(files.Text[Path.Combine(result.OutputDirectory, "manifest.json")]);
        var serverVersion = manifest.RootElement.GetProperty("Metadata").GetProperty("ServerVersion");
        var definitions = manifest.RootElement.GetProperty("Definitions");
        var collection = definitions.GetProperty("Collections").EnumerateArray().Single();
        using var options = JsonDocument.Parse(collection.GetProperty("OptionsJson").GetString()!);
        using var validator = JsonDocument.Parse(collection.GetProperty("Validation").GetProperty("ValidatorJson").GetString()!);
        var indexes = collection.GetProperty("Indexes").EnumerateArray().ToArray();
        var view = definitions.GetProperty("Views").EnumerateArray().Single();

        Assert.Multiple(() =>
        {
            Assert.That(manifest.RootElement.GetProperty("FormatVersion").GetInt32(), Is.EqualTo(3));
            Assert.That(manifest.RootElement.GetProperty("Metadata").GetProperty("Version").GetInt32(), Is.EqualTo(2));
            Assert.That(serverVersion.GetProperty("Status").GetString(), Is.EqualTo("Available"));
            Assert.That(serverVersion.GetProperty("Version").GetString(), Is.EqualTo(ExpectedServerVersion));
            Assert.That(manifest.RootElement.GetProperty("Metadata").GetProperty("Topology").GetProperty("Status").GetString(), Is.EqualTo("Available"));
            Assert.That(manifest.RootElement.GetProperty("Metadata").GetProperty("Topology").GetProperty("Kind").GetString(), Is.EqualTo("Standalone"));
            Assert.That(manifest.RootElement.GetProperty("Metadata").GetProperty("FeatureCompatibilityVersion").GetProperty("Status").GetString(), Is.EqualTo("Available"));
            Assert.That(manifest.RootElement.GetProperty("Metadata").GetProperty("FeatureCompatibilityVersion").GetProperty("Version").GetString(), Is.EqualTo("8.0"));
            Assert.That(collection.GetProperty("Name").GetString(), Is.EqualTo("items"));
            Assert.That(options.RootElement.GetProperty("capped").GetBoolean(), Is.True);
            Assert.That(options.RootElement.TryGetProperty("validator", out _), Is.False);
            Assert.That(validator.RootElement.GetProperty("$jsonSchema").GetProperty("bsonType").GetString(), Is.EqualTo("object"));
            Assert.That(collection.GetProperty("Validation").GetProperty("ValidationAction").GetInt32(), Is.EqualTo((int)CollectionValidationAction.Warn));
            Assert.That(indexes.Select(index => index.GetProperty("Name").GetString()), Is.EquivalentTo(ExpectedIndexNames));
            Assert.That(indexes.Single(index => index.GetProperty("Name").GetString() == "title_1")
                .GetProperty("OptionsJson").GetString(), Does.Contain("unique"));
            Assert.That(view.GetProperty("Name").GetString(), Is.EqualTo("active_items"));
            Assert.That(view.GetProperty("ViewOn").GetString(), Is.EqualTo("items"));
            Assert.That(view.GetProperty("PipelineJson").GetString(), Does.Contain("$match"));
            Assert.That(state.FindCalls, Is.EqualTo(ExpectedDocumentReads), "Metadata capture must not read documents beyond the normal export pass.");
            Assert.That(files.DirectoryCreateCount, Is.EqualTo(1));
        });
    }

    [Test]
    public async Task ExportRecordsExplicitUnavailableServerVersionWithoutLeakingCommandError()
    {
        var state = MongoDatabaseExportDefinitionsDatabaseState.Create(ExpectedServerVersion);
        state.FailBuildInfo = true;
        state.FailHello = true;
        state.FailFcv = true;
        var files = new MongoDatabaseExportDefinitionsMemoryExportFiles();
        var service = CreateService(state, files);
        var profile = ConnectionProfile.Create("Local", "mongodb://private-user:private-secret@private-host.example:27017/source");

        var result = await service.ExportDatabaseAsync(profile, new DatabaseExportRequest("source"));
        var manifestText = files.Text[Path.Combine(result.OutputDirectory, "manifest.json")];
        using var manifest = JsonDocument.Parse(manifestText);
        var serverVersion = manifest.RootElement.GetProperty("Metadata").GetProperty("ServerVersion");

        Assert.Multiple(() =>
        {
            Assert.That(serverVersion.GetProperty("Status").GetString(), Is.EqualTo("Unavailable"));
            Assert.That(serverVersion.GetProperty("Version").ValueKind, Is.EqualTo(JsonValueKind.Null));
            Assert.That(manifest.RootElement.GetProperty("Metadata").GetProperty("Topology").GetProperty("Status").GetString(), Is.EqualTo("Unavailable"));
            Assert.That(manifest.RootElement.GetProperty("Metadata").GetProperty("FeatureCompatibilityVersion").GetProperty("Status").GetString(), Is.EqualTo("Unavailable"));
            Assert.That(manifestText, Does.Not.Contain("private-secret"));
            Assert.That(manifestText, Does.Not.Contain("private-host.example"));
            Assert.That(manifestText, Does.Not.Contain("Synthetic buildInfo error"));
            Assert.That(state.FindCalls, Is.EqualTo(ExpectedDocumentReads));
        });
    }

    [Test]
    public async Task ExportClassifiesMongosWithoutPersistingServerAddresses()
    {
        var state = MongoDatabaseExportDefinitionsDatabaseState.Create(ExpectedServerVersion);
        state.HelloResponse = new BsonDocument
        {
            { "msg", "isdbgrid" },
            { "hosts", new BsonArray { "private-mongo-a:27017", "private-mongo-b:27017" } }
        };
        var files = new MongoDatabaseExportDefinitionsMemoryExportFiles();
        var service = CreateService(state, files);
        var profile = ConnectionProfile.Create("Local", "mongodb://private-user:private-secret@private-host.example:27017");

        var result = await service.ExportDatabaseAsync(profile, new DatabaseExportRequest("source"));
        var manifestText = files.Text[Path.Combine(result.OutputDirectory, "manifest.json")];
        using var manifest = JsonDocument.Parse(manifestText);
        var topology = manifest.RootElement.GetProperty("Metadata").GetProperty("Topology");

        Assert.Multiple(() =>
        {
            Assert.That(topology.GetProperty("Status").GetString(), Is.EqualTo("Available"));
            Assert.That(topology.GetProperty("Kind").GetString(), Is.EqualTo("Mongos"));
            Assert.That(manifestText, Does.Not.Contain("private-mongo-a"));
            Assert.That(manifestText, Does.Not.Contain("private-mongo-b"));
            Assert.That(manifestText, Does.Not.Contain("private-host.example"));
            Assert.That(manifestText, Does.Not.Contain("private-secret"));
        });
    }

    [Test]
    public void ExportFailsClosedWhenIndexMetadataCannotBeRead()
    {
        var state = MongoDatabaseExportDefinitionsDatabaseState.Create(ExpectedServerVersion);
        state.FailIndexRead = true;
        var files = new MongoDatabaseExportDefinitionsMemoryExportFiles();
        var service = CreateService(state, files);
        var profile = ConnectionProfile.Create("Local", "mongodb://localhost:27017");

        var failure = Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            service.ExportDatabaseAsync(profile, new DatabaseExportRequest("source")));

        Assert.Multiple(() =>
        {
            Assert.That(failure!.Message, Does.Contain("Permissão insuficiente"));
            Assert.That(failure.Message, Does.Contain("índices"));
            Assert.That(files.DirectoryCreateCount, Is.Zero, "A exportação aborta antes de criar pacote parcial.");
            Assert.That(files.Text, Is.Empty);
            Assert.That(state.FindCalls, Is.Empty, "Nenhuma leitura de documentos começa após falha de captura de metadados.");
        });
    }

    [Test]
    public void CreateIndexesCommandContainsOneDocumentSpecification()
    {
        var serviceType = typeof(MongoWorkspaceService).Assembly.GetType(
            "EsilvaSoft.KapibaraStudio.Infrastructure.MongoDatabaseExportImportService", throwOnError: true)!;
        var method = serviceType.GetMethod("BuildCreateIndexesCommand", BindingFlags.NonPublic | BindingFlags.Static)!;

        var command = (BsonDocument)method.Invoke(null,
            ["items", "title_1", new BsonDocument("title", 1), new BsonDocument("unique", true)])!;
        var indexes = command["indexes"].AsBsonArray;

        Assert.Multiple(() =>
        {
            Assert.That(indexes, Has.Count.EqualTo(1));
            Assert.That(indexes[0].AsBsonDocument["name"].AsString, Is.EqualTo("title_1"));
            Assert.That(indexes[0].AsBsonDocument["key"].AsBsonDocument, Is.EqualTo(new BsonDocument("title", 1)));
            Assert.That(indexes[0].AsBsonDocument["unique"].AsBoolean, Is.True);
        });
    }

    private static MongoWorkspaceService CreateService(MongoDatabaseExportDefinitionsDatabaseState state, MongoDatabaseExportDefinitionsMemoryExportFiles files) =>
        new(files, clients: new MongoDatabaseExportDefinitionsFakeClientPool(new MongoDatabaseExportDefinitionsFakeMongoDriver(state)));










}
