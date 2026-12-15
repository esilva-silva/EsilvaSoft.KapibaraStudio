using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Infrastructure;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Testing;
using MongoDB.Driver;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

[TestFixture]
public sealed class MongoExportFilePortTests
{
    [Test]
    public async Task ExtendedJsonImportReadsOnlyThroughInjectedFilePort()
    {
        var files = new InMemoryExportFiles();
        files.Text["collection.json"] = "[{\"_id\":{\"$oid\":\"507f1f77bcf86cd799439011\"},\"name\":\"Ana\"}]";

        var documents = await MongoWorkspaceService.ReadExportDocumentsAsync(files, "collection.json", CancellationToken.None);

        Assert.That(documents, Has.Count.EqualTo(1));
        Assert.That(documents[0]["_id"].AsObjectId.ToString(), Is.EqualTo("507f1f77bcf86cd799439011"));
        Assert.That(documents[0]["name"].AsString, Is.EqualTo("Ana"));
    }

    [Test]
    public void ImportResolvesRelativeSourceThroughPortBeforeCheckingDirectory()
    {
        var normalized = SyntheticPaths.Combine("exports", "catalogo");
        var files = new InMemoryExportFiles { NormalizedPath = normalized };
        var service = new MongoWorkspaceService(files, clients: new MongoExportFilePortTestRefusingMongoClientPool());
        var profile = ConnectionProfile.Create("Local", "mongodb://localhost:27017");

        var failure = Assert.ThrowsAsync<DirectoryNotFoundException>(() =>
            service.ImportDatabaseAsync(profile, new DatabaseImportRequest("relative-export", "catalogo")));

        Assert.That(failure!.Message, Does.Contain(normalized));
        Assert.That(files.PathToNormalize, Is.EqualTo("relative-export"));
        Assert.That(files.DirectoryToCheck, Is.EqualTo(normalized));
    }

    [Test]
    public void ImportRejectsNonAbsoluteAdapterPathBeforeRequestingFilesOrMongo()
    {
        var files = new InMemoryExportFiles { NormalizedPath = "still-relative" };
        var service = new MongoWorkspaceService(files, clients: new MongoExportFilePortTestRefusingMongoClientPool());
        var profile = ConnectionProfile.Create("Local", "mongodb://localhost:27017");

        Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.ImportDatabaseAsync(profile, new DatabaseImportRequest("relative-export", "catalogo")));

        Assert.That(files.DirectoryToCheck, Is.Null);
    }
}
