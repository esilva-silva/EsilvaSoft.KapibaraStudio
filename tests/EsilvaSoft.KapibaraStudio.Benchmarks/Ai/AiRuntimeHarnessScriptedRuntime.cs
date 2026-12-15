using EsilvaSoft.KapibaraStudio.Infrastructure;
using System.Runtime.CompilerServices;
using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Infrastructure.LocalAi;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;
using EsilvaSoft.KapibaraStudio.SystemAdapters;
using NUnit.Framework;

namespace EsilvaSoft.KapibaraStudio.Benchmarks.Ai;

/// <summary>
/// Runtime com tempos programados: entrega pedaços e mede TTFT e total pelo relógio declarado, sem dormir. Prova a
/// lógica do harness; não diz nada sobre modelo nenhum.
/// </summary>
internal sealed class AiRuntimeHarnessScriptedRuntime : ILocalModelRuntime
{
    public TimeSpan FirstToken { get; init; } = TimeSpan.FromMilliseconds(40);
    public TimeSpan PerToken { get; init; } = TimeSpan.FromMilliseconds(5);
    public int Initializations { get; private set; }
    public int Generations { get; private set; }

    public Task InitializeAsync(LocalModelDefinition model, AutocompleteSettings settings, CancellationToken cancellationToken = default)
    {
        Initializations++;
        return Task.CompletedTask;
    }

    public Task<ModelGenerationResult> GenerateAsync(ModelGenerationRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        Generations++;
        var tokens = Math.Min(request.MaximumTokens, 8);
        return Task.FromResult(new ModelGenerationResult("db.find({})", tokens, Elapsed(tokens), "cpu") { TimeToFirstToken = FirstToken });
    }

    public async IAsyncEnumerable<GeneratedChunk> StreamAsync(ModelGenerationRequest request,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        Generations++;
        var tokens = Math.Min(request.MaximumTokens, 8);
        for (var index = 0; index < tokens; index++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            yield return new GeneratedChunk("x", index + 1, false);
        }
        await Task.Yield();
        yield return new GeneratedChunk("", tokens, true) { Elapsed = Elapsed(tokens), TimeToFirstToken = FirstToken, Provider = "cpu" };
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    private TimeSpan Elapsed(int tokens) => FirstToken + (PerToken * Math.Max(0, tokens - 1));
}
