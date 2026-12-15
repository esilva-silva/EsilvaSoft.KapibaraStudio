using System.Collections.Concurrent;
using EsilvaSoft.KapibaraStudio.Infrastructure.LocalAi;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

/// <summary>One set of synthetic search parameters. The production worker owns the parameters, generator and decoder.</summary>
internal sealed class OnnxGenerationProbe(params int?[] steps) : IDisposable
{
    internal ConcurrentQueue<string> Events { get; } = new();
    internal TaskCompletionSource Released { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    internal TaskCompletionSource Terminated { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    internal Func<int, string> Decode { get; init; } = token => ((char)token).ToString();
    internal Func<string> Flush { get; init; } = () => "";

    internal IAsyncEnumerable<GeneratedChunk> Run(PrefixSessionCache<IOnnxTokenGenerator> sessions, ModelGenerationRequest request,
        CancellationToken cancellationToken = default)
    {
        var stream = new OnnxGenerationStream(request, [10, 20], new HashSet<int> { 999 }, "cpu", false,
            sessions, request.PrefixCache is null ? null : 4, 2048, null);
        return stream.RunAsync(() => this, probe => new SyntheticOnnxGenerator(probe, steps),
            () => new SyntheticOnnxDecoder(this), cancellationToken);
    }

    public void Dispose()
    {
        Events.Enqueue("parameters.dispose");
        Released.TrySetResult();
    }
}
