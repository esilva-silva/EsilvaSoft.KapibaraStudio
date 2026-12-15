using System.Runtime.CompilerServices;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;

namespace EsilvaSoft.KapibaraStudio.UnitTests;


/// <summary>
/// Serviço mínimo que <strong>não</strong> sobrescreve <see cref="ILocalAiModelService.StreamAsync"/>: existe para
/// exercitar o corpo padrão do membro, que precisa continuar entregando um único pedaço final.
/// </summary>
internal sealed class NonStreamingModelServiceFake : ILocalAiModelService
{
    private static readonly LocalModelDefinition Model = new("qwen-test", "Qwen Coder", "models", "Qwen2.5-Coder");
    public int Generations { get; private set; }
    public string DefaultDirectory => "models";
    public LocalModelStatus Status => new(LocalModelState.Ready, "pronto");
    public LocalModelDefinition? LoadedModel => Model;
    public event EventHandler? StatusChanged { add { } remove { } }
    public Task<IReadOnlyList<LocalModelValidation>> DiscoverModelsAsync(string? directory = null, CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<LocalModelValidation>>([]);
    public Task<LocalModelValidation> ValidateModelAsync(string path, CancellationToken cancellationToken = default)
        => Task.FromResult(new LocalModelValidation(Model, Status));
    public Task<IReadOnlyList<AiHardwareDevice>> GetAvailableHardwareAsync(CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<AiHardwareDevice>>([]);
    public LocalModelCapabilities GetCapabilities() => Model.Capabilities;
    public Task<LocalModelDefinition> LoadModelAsync(LocalModelRole role, AutocompleteSettings settings, CancellationToken cancellationToken = default)
        => Task.FromResult(Model);
    public Task UnloadModelAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    public Task SwitchModelAsync(AutocompleteSettings settings, CancellationToken cancellationToken = default) => Task.CompletedTask;
    public void CancelGeneration() { }
    public Task<LocalModelTestReport> TestModelAsync(AutocompleteSettings settings, CancellationToken cancellationToken = default)
        => Task.FromResult(new LocalModelTestReport(true, "ok", []));
    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    public Task<LocalModelGeneration> GenerateAsync(LocalModelRole role, AutocompleteSettings settings,
        Func<LocalModelDefinition, ModelGenerationRequest> request, AiRequestPriority priority,
        AiModelLoadPolicy load = AiModelLoadPolicy.LoadIfNeeded, CancellationToken cancellationToken = default)
    {
        Generations++;
        return Task.FromResult(new LocalModelGeneration(Model,
            new ModelGenerationResult("find({})", 3, TimeSpan.FromMilliseconds(7), "cpu") { TimeToFirstToken = TimeSpan.FromMilliseconds(2) }));
    }
}
