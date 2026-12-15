using System.Runtime.CompilerServices;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;

namespace EsilvaSoft.KapibaraStudio.Testing;


/// <summary>
/// Runtime local roteirizado para o agente: cada passo do roteiro é uma geração, com ids de token para os delimitadores
/// de raciocínio. Registra os pedidos recebidos; não carrega pesos nem usa rede.
/// </summary>
internal sealed class ScriptedAgentRuntime : ILocalModelRuntime
{
    private readonly Queue<ScriptedAgentStep> _steps = new();
    public List<ModelGenerationRequest> Requests { get; } = [];
    /// <summary>Por pedido: havia sessão de geração e ela ainda estava viva quando o passo começou.</summary>
    public List<bool> SessionOpenAtStart { get; } = [];
    public TaskCompletionSource Held { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public int Initializations { get; private set; }
    public LocalModelRuntimeInfo? RuntimeInfo => null;

    public ScriptedAgentRuntime Then(params GeneratedChunk[] chunks) { _steps.Enqueue(new ScriptedAgentStep(chunks)); return this; }
    public ScriptedAgentRuntime Then(ScriptedAgentStep step) { _steps.Enqueue(step); return this; }

    public Task InitializeAsync(LocalModelDefinition model, AutocompleteSettings settings, CancellationToken cancellationToken = default)
    {
        Initializations++;
        return Task.CompletedTask;
    }

    public Task<ModelGenerationResult> GenerateAsync(ModelGenerationRequest request, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException("O agente local usa streaming.");

    public async IAsyncEnumerable<GeneratedChunk> StreamAsync(ModelGenerationRequest request,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        Requests.Add(request);
        SessionOpenAtStart.Add(request.PrefixCache is { } session && !session.SessionLifetime.IsCancellationRequested);
        if (!_steps.TryDequeue(out var step)) throw new InvalidOperationException("Roteiro esgotado: o provider gerou um passo a mais.");
        if (step.Failure is not null) throw step.Failure;
        var generated = 0;
        foreach (var chunk in step.Chunks)
        {
            cancellationToken.ThrowIfCancellationRequested();
            await Task.Yield();
            yield return chunk with { GeneratedTokens = ++generated };
        }
        if (step.HoldAtEnd)
        {
            Held.TrySetResult();
            await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken).ConfigureAwait(false);
        }
        yield return new GeneratedChunk("", generated, true) { Provider = "cpu" };
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}
