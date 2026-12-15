using System.Text;
using EsilvaSoft.KapibaraStudio.Application.SchemaLearning;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Infrastructure;
using LiteDB;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests;

internal sealed class LiteDbSchemaLearningRepositoryTestTemporaryWorkspace : IAsyncDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "KapibaraStudio.Tests", Guid.NewGuid().ToString("N"));

    public LiteDbSchemaLearningRepositoryTestTemporaryWorkspace() => Directory.CreateDirectory(_directory);

    public string DatabasePath => Path.Combine(_directory, "workspace.db");

    public ValueTask DisposeAsync()
    {
        if (Directory.Exists(_directory)) Directory.Delete(_directory, recursive: true);
        return ValueTask.CompletedTask;
    }
}
