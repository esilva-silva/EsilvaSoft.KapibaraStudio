using EsilvaSoft.KapibaraStudio.Core;
using LiteDB;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests;

internal sealed class ConnectionCredentialRecoveryTestWorkspace : IDisposable
{
    private readonly string _directory = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "KapibaraStudio.Tests",
        "credential-recovery-" + Guid.NewGuid().ToString("N"));

    public ConnectionCredentialRecoveryTestWorkspace() => Directory.CreateDirectory(_directory);
    public string Path => System.IO.Path.Combine(_directory, "workspace.db");
    public string DirectoryPath => _directory;

    /// <summary>Offline access only while no owner is open; simulates older or foreign persisted rows.</summary>
    public void Raw(Action<LiteDatabase> action)
    {
        using var database = new LiteDatabase($"Filename={Path};Connection=direct");
        action(database);
    }

    public void SeedLegacy(ConnectionProfile profile) => Raw(database =>
        database.GetCollection<BsonDocument>("connectionProfiles").Insert(new BsonDocument
        {
            ["_id"] = profile.Id,
            ["Name"] = profile.Name,
            ["ConnectionString"] = profile.ConnectionString,
            ["LocalAiContextEnabled"] = true
        }));

    public void Dispose()
    {
        if (Directory.Exists(_directory)) LiteDbTeardownDiagnostics.DeleteDirectory(_directory);
    }
}
