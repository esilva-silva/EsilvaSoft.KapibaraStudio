using EsilvaSoft.KapibaraStudio.LocalAi.Core;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Core;



namespace EsilvaSoft.KapibaraStudio.Testing;

internal sealed class CompletionRuntimeFake : ILocalModelRuntime
{
    public int Initializations { get; private set; }
    public int Generations { get; private set; }
    public int Disposals { get; private set; }
    public bool Disposed => Disposals != 0;
    public Func<ModelGenerationRequest, CancellationToken, Task<ModelGenerationResult>> Handler { get; set; } = (_, _) =>
        Task.FromResult(new ModelGenerationResult("collection.find({})", 6, TimeSpan.FromMilliseconds(5), "cpu"));
    public Func<CancellationToken, Task> OnInitialize { get; set; } = _ => Task.CompletedTask;
    public LocalModelRuntimeInfo? RuntimeInfo { get; set; }
    public Task InitializeAsync(LocalModelDefinition model, AutocompleteSettings settings, CancellationToken cancellationToken = default)
    { Initializations++; return OnInitialize(cancellationToken); }
    public Task<ModelGenerationResult> GenerateAsync(ModelGenerationRequest request, CancellationToken cancellationToken = default)
    { Generations++; return Handler(request, cancellationToken); }
    public ValueTask DisposeAsync() { Disposals++; return ValueTask.CompletedTask; }
}
