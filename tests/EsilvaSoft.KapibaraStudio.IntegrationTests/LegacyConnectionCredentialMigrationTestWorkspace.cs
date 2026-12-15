using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Infrastructure;
using LiteDB;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests;

internal sealed class LegacyConnectionCredentialMigrationTestWorkspace : IAsyncDisposable
{
    private readonly string _directory = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "KapibaraStudio.Tests",
        Guid.NewGuid().ToString("N"));

    public LegacyConnectionCredentialMigrationTestWorkspace() => Directory.CreateDirectory(_directory);
    public string Path => System.IO.Path.Combine(_directory, "workspace.db");

    public void SeedLegacy(ConnectionProfile profile)
    {
        // Open only before the repository owner. This simulates an older persisted row without using SaveAsync,
        // which now protects new credentials at save time.
        using var database = new LiteDatabase($"Filename={Path};Connection=direct");
        database.GetCollection<BsonDocument>("connectionProfiles").Insert(new BsonDocument
        {
            ["_id"] = profile.Id,
            ["Name"] = profile.Name,
            ["ConnectionString"] = profile.ConnectionString,
            ["LocalAiContextEnabled"] = true
        });
    }

    public ValueTask DisposeAsync()
    {
        var target = System.IO.Path.GetFullPath(_directory);
        var parent = System.IO.Path.GetFullPath(System.IO.Path.Combine(System.IO.Path.GetTempPath(), "KapibaraStudio.Tests"));
        if (!string.Equals(System.IO.Path.GetDirectoryName(target), parent,
                OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal))
            throw new InvalidOperationException("A limpeza deve ficar na pasta sintética do teste.");

        if (Directory.Exists(target)) LiteDbTeardownDiagnostics.DeleteDirectory(target);
        return ValueTask.CompletedTask;
    }
}
