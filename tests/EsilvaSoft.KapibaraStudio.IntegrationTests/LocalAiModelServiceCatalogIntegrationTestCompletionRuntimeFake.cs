using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Infrastructure;
using EsilvaSoft.KapibaraStudio.Infrastructure.LocalAi;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;
using static EsilvaSoft.KapibaraStudio.IntegrationTests.LocalModelDiskFixture;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests;

internal sealed class LocalAiModelServiceCatalogIntegrationTestCompletionRuntimeFake : ILocalModelRuntime
{
    public int Initializations { get; private set; }
    public Task InitializeAsync(LocalModelDefinition model, AutocompleteSettings settings, CancellationToken cancellationToken = default)
    {
        Initializations++;
        return Task.CompletedTask;
    }

    public Task<ModelGenerationResult> GenerateAsync(ModelGenerationRequest request, CancellationToken cancellationToken = default) =>
        Task.FromResult(new ModelGenerationResult("find({})", 3, TimeSpan.FromMilliseconds(3), "cpu"));

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}
