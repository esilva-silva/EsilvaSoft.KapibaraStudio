using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Threading.Channels;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;

namespace EsilvaSoft.KapibaraStudio.Infrastructure.LocalAi;

/// <summary>One request. The worker owns all generation resources until the reader has observed its completion.</summary>
internal sealed class OnnxGenerationStream(ModelGenerationRequest request, int[] input, IReadOnlySet<int> stops,
    string provider, bool fellBack, PrefixSessionCache<IOnnxTokenGenerator> sessions, int? cacheCapacity,
    int cacheContextLength, IAutocompleteDiagnostics? diagnostics)
{
    private readonly string[] _stopTexts = StopTexts(request);

    internal async IAsyncEnumerable<GeneratedChunk> RunAsync<TParameters>(Func<TParameters> createParameters,
        Func<TParameters, IOnnxTokenGenerator> createGenerator, Func<IIncrementalDecoder> createDecoder,
        [EnumeratorCancellation] CancellationToken cancellationToken = default) where TParameters : IDisposable
    {
        var channel = Channel.CreateUnbounded<GeneratedChunk>(new UnboundedChannelOptions { SingleReader = true, SingleWriter = true });
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, request.PrefixCache?.SessionLifetime ?? default);
        var token = linked.Token;
        var worker = Task.Run(() =>
        {
            try
            {
                token.ThrowIfCancellationRequested();
                using var parameters = createParameters();
                Generate(() => createGenerator(parameters), createDecoder, channel.Writer, token);
            }
            finally { channel.Writer.TryComplete(); }
        }, CancellationToken.None);
        var finalDelivered = false;
        try
        {
            await foreach (var chunk in channel.Reader.ReadAllAsync(token).ConfigureAwait(false))
            {
                // ReadAllAsync pode drenar itens já enfileirados sem verificar novamente o cancelamento.
                // Não entregar tokens/final depois de Esc, mesmo quando o trabalhador já terminou.
                token.ThrowIfCancellationRequested();
                finalDelivered |= chunk.IsFinal;
                yield return chunk;
            }
            await worker.ConfigureAwait(false);
        }
        finally
        {
            // Abandono da enumeração ou cancelamento: encerra a sessão nativa e espera o gerador ser liberado.
            // O consumidor pode encerrar ao receber o final. Nesse caso só aguardamos a limpeza,
            // preservando a sessão válida; abandono/cancelamento antes do final sempre invalida.
            if (!finalDelivered) await linked.CancelAsync().ConfigureAwait(false);
            try { await worker.ConfigureAwait(false); }
            catch (OperationCanceledException) { diagnostics?.Record("generation.stopped", cancellationToken.IsCancellationRequested ? "cancelado" : "abandonado"); }
            // Qualquer outra falha do trabalhador já subiu pelo laço acima; aqui ela seria a mesma exceção duas vezes.
            catch (Exception) { }
            var cancelled = cancellationToken.IsCancellationRequested || request.PrefixCache?.SessionLifetime.IsCancellationRequested == true;
            if ((!finalDelivered || cancelled || worker.IsFaulted) && request.PrefixCache is not null)
                sessions.InvalidateSession(PrefixReusePolicy.SessionKey(request), worker.IsFaulted ? "failure" : cancelled ? "cancelled" : "abandoned");
        }
    }

    /// <summary>Parada por texto: o sufixo do editor (como antes) mais as sequências que o chamador declarar.</summary>
    private static string[] StopTexts(ModelGenerationRequest request) =>
        (request.Suffix.Length >= 2 ? new[] { request.Suffix } : [])
        .Concat(request.StopSequences?.Where(stop => !string.IsNullOrEmpty(stop)) ?? [])
        .Distinct(StringComparer.Ordinal).ToArray();

    private void Generate(Func<IOnnxTokenGenerator> createGenerator, Func<IIncrementalDecoder> createDecoder,
        ChannelWriter<GeneratedChunk> writer, CancellationToken cancellationToken)
    {
        var window = _stopTexts.Length == 0 ? 0 : _stopTexts.Max(stop => stop.Length) - 1;
        var cache = request.PrefixCache;
        cancellationToken.ThrowIfCancellationRequested();
        using var session = cacheCapacity is { } capacity ? sessions.Acquire(PrefixReusePolicy.SessionKey(request), capacity,
            cacheContextLength, createGenerator, cache!.SessionLifetime) : null;
        using var transient = session is null ? createGenerator() : null;
        var generator = session?.Generator ?? transient!;
        // Bloco mínimo reprocessado e teto do chamador: ver PrefixSessionCache.ReusableTokensForPrompt.
        var reused = session is null ? 0 : PrefixSessionCache<IOnnxTokenGenerator>.ReusableTokensForPrompt(session.Tokens, input, cache?.CapTokens);
        using var decoder = createDecoder();
        var watch = Stopwatch.StartNew();
        TimeSpan? firstToken = null;
        var generated = 0;
        var stopped = false;
        var registration = cancellationToken.Register(() =>
        {
            try { generator.SetTerminated(true); }
            catch (Exception) { diagnostics?.Record("generation.cancel.failed"); }
        });
        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (session is not null && session.Tokens.Length > 0) generator.RewindTo(reused);
            generator.AppendTokens(input.AsSpan(reused).ToArray());
            var previousCount = input.Length;
            var tail = "";
            for (var i = 0; i < request.MaximumTokens && !generator.IsDone(); i++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var sequence = generator.NextSequence();
                cancellationToken.ThrowIfCancellationRequested();
                if (!GeneratedTokenReader.TryRead(sequence, previousCount, out var id))
                { stopped = true; break; }
                previousCount++;
                if (generated == 0) diagnostics?.Record("provider.generation.first-token");
                firstToken ??= watch.Elapsed;
                if (stops.Contains(id)) { stopped = true; break; }
                generated++;
                var piece = decoder.Append(id);
                cancellationToken.ThrowIfCancellationRequested();
                // Empty text still carries a token boundary (UTF-8 fragments and reasoning delimiters).
                writer.TryWrite(new GeneratedChunk(piece, generated, false) { TokenId = id });
                if (_stopTexts.Length == 0) continue;
                // Só a cauda importa: uma ocorrência nova termina dentro do pedaço recém-decodificado.
                tail += piece;
                if (Array.Exists(_stopTexts, stop => tail.Contains(stop, StringComparison.Ordinal))) { stopped = true; break; }
                if (tail.Length > window) tail = tail[^window..];
            }
            cancellationToken.ThrowIfCancellationRequested();
            if (session is not null) session.Tokens = input;
            EsilvaSoft.KapibaraStudio.Autocomplete.Core.AutocompleteMetrics.PrefixCacheReusedTokens.Record(reused);
            if (session is not null)
            {
                var outcome = new KeyValuePair<string, object?>("outcome", reused > 0 ? "hit" : "miss");
                EsilvaSoft.KapibaraStudio.Autocomplete.Core.AutocompleteMetrics.PrefixCacheLookup.Add(1, outcome);
                if (firstToken is { } ttft)
                    EsilvaSoft.KapibaraStudio.Autocomplete.Core.AutocompleteMetrics.PrefixCacheTimeToFirstToken.Record(ttft.TotalMilliseconds, outcome);
            }
            var final = decoder.Flush();
            cancellationToken.ThrowIfCancellationRequested();
            writer.TryWrite(new GeneratedChunk(final, generated, true)
            {
                Elapsed = watch.Elapsed, TimeToFirstToken = firstToken, Provider = provider,
                IsComplete = generated < request.MaximumTokens || stopped, UsedCpuFallback = fellBack,
                PrefixCacheReusedTokens = reused
            });
        }
        catch
        {
            if (session is not null)
            {
                sessions.Invalidate(session, cancellationToken.IsCancellationRequested ? "cancelled" : "failure");
            }
            cancellationToken.ThrowIfCancellationRequested();
            throw;
        }
        finally
        {
            // Dispose the callback before touching or disposing its generator; recover the reusable session.
            registration.Dispose();
            if (cancellationToken.IsCancellationRequested)
            {
                if (session is not null) sessions.Invalidate(session, "cancelled");
                generator.SetTerminated(false);
            }
        }
    }
}
