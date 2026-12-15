using System.Runtime.CompilerServices;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

/// <summary>
/// Runtime falso determinístico com streaming de verdade: entrega os pedaços configurados e, opcionalmente, para no
/// meio até que o teste libere — é assim que a preempção por prioridade fica observável sem tempo de parede.
/// </summary>
internal sealed class StreamingRuntimeFake : ILocalModelRuntime
{
    public int Initializations { get; private set; }
    public int Generations { get; private set; }
    public int Streams { get; private set; }
    public bool Disposed { get; private set; }
    public IReadOnlyList<string> Chunks { get; set; } = ["db.", "Customers.", "find({})"];
    public TaskCompletionSource? Hold { get; set; }
    public TaskCompletionSource Entered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public Exception? Failure { get; set; }
    public LocalModelRuntimeInfo? RuntimeInfo { get; set; }

    public Task InitializeAsync(LocalModelDefinition model, AutocompleteSettings settings, CancellationToken cancellationToken = default)
    { Initializations++; return Task.CompletedTask; }

    public Task<ModelGenerationResult> GenerateAsync(ModelGenerationRequest request, CancellationToken cancellationToken = default)
    {
        Generations++;
        if (Failure is not null) return Task.FromException<ModelGenerationResult>(Failure);
        return Task.FromResult(new ModelGenerationResult(string.Concat(Chunks), Chunks.Count, TimeSpan.FromMilliseconds(12), "cpu")
        { TimeToFirstToken = TimeSpan.FromMilliseconds(4) });
    }

    public async IAsyncEnumerable<GeneratedChunk> StreamAsync(ModelGenerationRequest request,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        Streams++;
        if (Failure is not null) throw Failure;
        if (Hold is { } hold)
        {
            Entered.TrySetResult();
            await hold.Task.WaitAsync(cancellationToken).ConfigureAwait(false);
        }
        var generated = 0;
        foreach (var chunk in Chunks)
        {
            cancellationToken.ThrowIfCancellationRequested();
            await Task.Yield();
            yield return new GeneratedChunk(chunk, ++generated, false);
        }

        yield return new GeneratedChunk("", generated, true)
        { Elapsed = TimeSpan.FromMilliseconds(12), TimeToFirstToken = TimeSpan.FromMilliseconds(4), Provider = "cpu" };
    }

    public ValueTask DisposeAsync() { Disposed = true; return ValueTask.CompletedTask; }
}
