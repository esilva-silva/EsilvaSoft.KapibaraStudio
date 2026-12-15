using EsilvaSoft.KapibaraStudio.Infrastructure.LocalAi;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Infrastructure;
using EsilvaSoft.KapibaraStudio.Desktop;
using Microsoft.Extensions.DependencyInjection;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class RecordingRuntime(List<string> log) : ILocalModelRuntime
{
    private string _name = "";
    public Task InitializeAsync(LocalModelDefinition model, AutocompleteSettings settings, CancellationToken cancellationToken = default)
    {
        _name = model.Name;
        log.Add("load " + _name);
        return Task.CompletedTask;
    }

    public Task<ModelGenerationResult> GenerateAsync(ModelGenerationRequest request, CancellationToken cancellationToken = default)
    {
        log.Add("generate " + _name);
        return Task.FromResult(new ModelGenerationResult("find({})", 3, TimeSpan.FromMilliseconds(3), "cpu"));
    }

    public ValueTask DisposeAsync()
    {
        log.Add("unload " + _name);
        return ValueTask.CompletedTask;
    }
}
