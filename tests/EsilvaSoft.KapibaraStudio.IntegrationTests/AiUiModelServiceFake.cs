using System.Runtime.CompilerServices;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Media.Imaging;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Completion;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.UnitTests;
using EsilvaSoft.KapibaraStudio.Desktop;
using EsilvaSoft.KapibaraStudio.Desktop.SyntaxHighlighting;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests;

/// <summary>
/// Serviço de modelo falso desenhado para a interface da IA explícita: recusa tipada por motivo, geração represada
/// por uma porteira que o teste abre quando quer e a opção de <em>ignorar</em> o cancelamento, que é o único jeito
/// honesto de provar que um resultado obsoleto não chega à tela.
/// </summary>
internal sealed class AiUiModelServiceFake : ILocalAiModelService
{
    /// <summary>Recusa a devolver em <see cref="LoadModelAsync"/>; nula deixa a geração seguir.</summary>
    public LocalModelUnavailableException? Refusal { get; set; }
    /// <summary>Pedaços entregues em sequência; o último passo final é acrescentado pelo próprio falso.</summary>
    public IReadOnlyList<string> Chunks { get; set; } = ["status: 'A'"];
    /// <summary>Porteira da geração: enquanto não for aberta, nada é gerado.</summary>
    public TaskCompletionSource Gate { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    /// <summary>Segurar a geração na porteira até o teste abri-la.</summary>
    public bool UseGate { get; set; }
    /// <summary>Falso reproduz um provedor que ignora o token e responde de qualquer jeito.</summary>
    public bool HonourCancellation { get; set; } = true;
    /// <summary>Token que o serviço recebeu; é nele que se lê se o cancelamento chegou até aqui.</summary>
    public CancellationToken Observed { get; private set; }
    /// <summary>A enumeração terminou — por esgotamento ou por abandono.</summary>
    public bool StreamFinished { get; private set; }
    /// <summary>O cancelamento chegou ao serviço de modelo.</summary>
    public bool Cancelled => Observed.IsCancellationRequested;
    /// <summary>Quantas vezes o modelo foi pedido; zero prova que a privacidade barrou antes do modelo.</summary>
    public int LoadCalls { get; private set; }
    /// <summary>A geração chegou a ser iniciada.</summary>
    public bool StreamStarted { get; private set; }
    /// <summary>Depois dos pedaços, uma prioridade maior toma o modelo (chat ou teste de modelo).</summary>
    public bool PreemptAfterChunks { get; set; }

    public LocalModelDefinition Definition { get; set; } = new("qwen-test", "Qwen Coder", "models", "Qwen2.5-Coder");
    public string DefaultDirectory => "models";
    public LocalModelStatus Status { get; } = new(LocalModelState.Ready, "pronto");
    public LocalModelDefinition? LoadedModel => Definition;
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
        return Refusal is { } refusal ? Task.FromException<LocalModelDefinition>(refusal) : Task.FromResult(Definition);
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
        => Task.FromResult(new LocalModelGeneration(Definition,
            new ModelGenerationResult(string.Concat(Chunks), Chunks.Count, TimeSpan.FromMilliseconds(1), "cpu")));

    public async IAsyncEnumerable<GeneratedChunk> StreamAsync(LocalModelRole role, AutocompleteSettings settings,
        Func<LocalModelDefinition, ModelGenerationRequest> request, AiRequestPriority priority,
        AiModelLoadPolicy load = AiModelLoadPolicy.LoadIfNeeded, [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        StreamStarted = true;
        Observed = cancellationToken;
        try
        {
            if (UseGate)
            {
                if (HonourCancellation) await Gate.Task.WaitAsync(cancellationToken);
                else await Gate.Task;
            }
            var generated = 0;
            foreach (var chunk in Chunks)
            {
                if (HonourCancellation) cancellationToken.ThrowIfCancellationRequested();
                await Task.Yield();
                yield return new GeneratedChunk(chunk, ++generated, false);
            }
            if (PreemptAfterChunks) throw new LocalModelPreemptedException();
            yield return new GeneratedChunk("", generated, true) { Elapsed = TimeSpan.FromMilliseconds(1), Provider = "cpu" };
        }
        finally { StreamFinished = true; }
    }
}
