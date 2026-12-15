using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.SchemaLearning;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Infrastructure;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests;

internal sealed class SchemaLearningIntegrationTestTemporaryWorkspace : IDisposable
{
    private readonly SyntheticDirectory _directory = new();
    public string DatabasePath => Path.Combine(_directory.Path, "workspace.db");
    public void Dispose() => _directory.Dispose();
}
