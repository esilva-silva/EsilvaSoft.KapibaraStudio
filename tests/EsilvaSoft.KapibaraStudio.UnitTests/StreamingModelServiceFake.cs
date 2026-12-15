using System.Runtime.CompilerServices;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

/// <summary>
/// Serviço de modelo falso que sabe transmitir. Existe para exercitar a prévia progressiva e para registrar o que o
/// provider explícito de fato pede: prioridade, política de carga e o <see cref="ModelGenerationRequest"/> montado.
/// </summary>
internal sealed class StreamingModelServiceFake : ILocalAiModelService
{
    public List<AiRequestPriority> Priorities { get; } = [];
    public List<AiModelLoadPolicy> Policies { get; } = [];
    public List<ModelGenerationRequest> Requests { get; } = [];
    public IReadOnlyList<string> Chunks { get; set; } = ["status", ": 'A'"];
    public int Calls => Requests.Count;

    /// <summary>Recusa por janela de contexto quando o orçamento do pedido passa deste valor; nulo nunca recusa.</summary>
    public int? ContextOverflowAbove { get; set; }

    /// <summary>Depois dos pedaços, a geração fica pendurada até o cancelamento — o caso do prazo rígido.</summary>
    public bool HangAfterChunks { get; set; }

    /// <summary>Depois dos pedaços, uma prioridade maior toma o modelo.</summary>
    public bool PreemptAfterChunks { get; set; }

    /// <summary>Sinalizado quando a geração está de fato pendurada; é a deixa para o teste avançar o relógio.</summary>
    public TaskCompletionSource Hanging { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>Há modelo carregado. Falso reproduz a primeira chamada, que ainda vai pagar a carga.</summary>
    public bool Loaded { get; set; } = true;

    public bool GenerationIsComplete { get; set; } = true;

    /// <summary>Quantas vezes a carga foi pedida.</summary>
    public int LoadCalls { get; private set; }

    public LocalModelDefinition Definition { get; set; } = new("qwen-test", "Qwen Coder", "models", "Qwen2.5-Coder");
    public string DefaultDirectory => "models";
    public LocalModelStatus Status { get; private set; } = new(LocalModelState.Ready, "pronto");
    public LocalModelDefinition? LoadedModel => Loaded ? Definition : null;
    public event EventHandler? StatusChanged;

    public Task<IReadOnlyList<LocalModelValidation>> DiscoverModelsAsync(string? directory = null, CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<LocalModelValidation>>([new(Definition, Status)]);
    public Task<LocalModelValidation> ValidateModelAsync(string path, CancellationToken cancellationToken = default)
        => Task.FromResult(new LocalModelValidation(Definition, Status));
    public Task<IReadOnlyList<AiHardwareDevice>> GetAvailableHardwareAsync(CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<AiHardwareDevice>>([]);
    public LocalModelCapabilities GetCapabilities() => Definition.Capabilities;
    public Task<LocalModelDefinition> LoadModelAsync(LocalModelRole role, AutocompleteSettings settings, CancellationToken cancellationToken = default)
    {
        LoadCalls++;
        Loaded = true;
        return Task.FromResult(Definition);
    }
    public Task UnloadModelAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    public Task SwitchModelAsync(AutocompleteSettings settings, CancellationToken cancellationToken = default) => Task.CompletedTask;
    public void CancelGeneration() { }
    public Task<LocalModelTestReport> TestModelAsync(AutocompleteSettings settings, CancellationToken cancellationToken = default)
        => Task.FromResult(new LocalModelTestReport(true, "ok", []));
    public ValueTask DisposeAsync() { StatusChanged?.Invoke(this, EventArgs.Empty); return ValueTask.CompletedTask; }

    public Task<LocalModelGeneration> GenerateAsync(LocalModelRole role, AutocompleteSettings settings,
        Func<LocalModelDefinition, ModelGenerationRequest> request, AiRequestPriority priority,
        AiModelLoadPolicy load = AiModelLoadPolicy.LoadIfNeeded, CancellationToken cancellationToken = default)
    {
        Record(request, priority, load);
        return Task.FromResult(new LocalModelGeneration(Definition,
            new ModelGenerationResult(string.Concat(Chunks), Chunks.Count, TimeSpan.FromMilliseconds(3), "cpu")
            { IsComplete = GenerationIsComplete }));
    }

    public async IAsyncEnumerable<GeneratedChunk> StreamAsync(LocalModelRole role, AutocompleteSettings settings,
        Func<LocalModelDefinition, ModelGenerationRequest> request, AiRequestPriority priority,
        AiModelLoadPolicy load = AiModelLoadPolicy.LoadIfNeeded, [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        Record(request, priority, load);
        var generation = Requests[^1];
        if (ContextOverflowAbove is { } limit && generation.ContextTokens > limit)
            throw new LocalModelUnavailableException("O contexto completo excede a janela do modelo.")
            { UnavailableReason = LocalModelUnavailableReason.ContextOverflow };
        var generated = 0;
        foreach (var chunk in Chunks)
        {
            cancellationToken.ThrowIfCancellationRequested();
            await Task.Yield();
            yield return new GeneratedChunk(chunk, ++generated, false);
        }

        if (PreemptAfterChunks) throw new LocalModelPreemptedException();
        if (HangAfterChunks)
        {
            Hanging.TrySetResult();
            await Task.Delay(Timeout.Infinite, cancellationToken);
        }

        yield return new GeneratedChunk("", generated, true) { Elapsed = TimeSpan.FromMilliseconds(3), Provider = "cpu" };
    }

    private void Record(Func<LocalModelDefinition, ModelGenerationRequest> request, AiRequestPriority priority, AiModelLoadPolicy load)
    {
        Priorities.Add(priority);
        Policies.Add(load);
        Requests.Add(request(Definition));
    }
}
