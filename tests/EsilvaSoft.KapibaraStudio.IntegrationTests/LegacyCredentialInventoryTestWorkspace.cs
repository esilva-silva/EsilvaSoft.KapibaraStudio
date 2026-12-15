using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Infrastructure;
using LiteDB;
using Microsoft.Extensions.DependencyInjection;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests;

internal sealed class LegacyCredentialInventoryTestWorkspace : IDisposable
{
    private readonly string _directory = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "KapibaraStudio.Tests",
        "credential-inventory-" + Guid.NewGuid().ToString("N"));

    public LegacyCredentialInventoryTestWorkspace() => Directory.CreateDirectory(_directory);
    public string Path => System.IO.Path.Combine(_directory, "workspace.db");
    public LiteDatabase OpenOffline() => new(Path);
    public void SeedLegacy(ConnectionProfile profile)
    {
        using var database = OpenOffline();
        database.GetCollection("connectionProfiles").Upsert(new BsonDocument
        {
            ["_id"] = profile.Id, ["Name"] = profile.Name,
            ["ConnectionString"] = profile.ConnectionString
        });
    }
    public void Dispose()
    {
        if (Directory.Exists(_directory)) LiteDbTeardownDiagnostics.DeleteDirectory(_directory);
    }
}
