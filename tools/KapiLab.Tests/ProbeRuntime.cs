using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.KapiLab.Core;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;
using NUnit.Framework;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Tests;

internal sealed class ProbeRuntime(Action? onInitialize = null) : ILocalModelRuntime
{
    public bool Initialized { get; private set; }
    public LocalModelRuntimeInfo? RuntimeInfo => null;
    public void SetLocalization(Func<string, string> localize) { }
    public Task InitializeAsync(LocalModelDefinition model, AutocompleteSettings settings, CancellationToken cancellationToken = default)
    {
        Initialized = true;
        onInitialize?.Invoke();
        return Task.CompletedTask;
    }
    public Task<ModelGenerationResult> GenerateAsync(ModelGenerationRequest request, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();
    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}
