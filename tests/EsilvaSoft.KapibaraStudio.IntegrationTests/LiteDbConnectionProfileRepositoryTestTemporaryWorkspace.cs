using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Infrastructure;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests;

internal sealed class LiteDbConnectionProfileRepositoryTestTemporaryWorkspace : IAsyncDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "KapibaraStudio.Tests", Guid.NewGuid().ToString("N"));

    public LiteDbConnectionProfileRepositoryTestTemporaryWorkspace()
    {
        Directory.CreateDirectory(_directory);
    }

    public string DatabasePath => Path.Combine(_directory, "workspace.db");

    public string DirectoryPath => _directory;

    public ValueTask DisposeAsync()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }

        return ValueTask.CompletedTask;
    }
}
