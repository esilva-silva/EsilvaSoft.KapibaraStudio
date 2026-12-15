using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Infrastructure.LocalAi;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

/// <summary>
/// Contrato padrão e fluxo de <see cref="OnnxLocalModelRuntime"/> sem carregar modelos ou pesos.
/// </summary>
[TestFixture]
public sealed class OnnxLocalModelRuntimeStreamingTests
{
    private static readonly ModelGenerationRequest Request = new("db.clientes.find({", "})", 2048, 24);
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    private static ModelGenerationRequest Cached(string key, CancellationToken lifetime = default) =>
        Request with { PrefixCache = new PrefixCacheState { SessionKey = key, Mode = PrefixCacheMode.Reuse, SessionLifetime = lifetime } };

    private static async Task<List<GeneratedChunk>> CollectAsync(IAsyncEnumerable<GeneratedChunk> stream)
    {
        var chunks = new List<GeneratedChunk>();
        await foreach (var chunk in stream) chunks.Add(chunk);
        return chunks;
    }

    [TestCase("no-growth")]
    [TestCase("stop-id")]
    [TestCase("done")]
    [TestCase("limit")]
    public async Task LastRealTokenIsDecodedExactlyOnceAndOnlyFlushIsFinal(string ending)
    {
        using var sessions = new PrefixSessionCache<IOnnxTokenGenerator>();
        int?[] steps = ending switch
        {
            "no-growth" => [65, null, 66],
            "stop-id" => [65, 999, 66],
            "done" => [65],
            _ => [65, 66]
        };
        var probe = new OnnxGenerationProbe(steps) { Flush = () => "!" };
        var request = ending == "limit" ? Request with { MaximumTokens = 1 } : Request;

        var chunks = await CollectAsync(probe.Run(sessions, request));

        Assert.That(chunks, Has.Count.EqualTo(2));
        Assert.That((chunks[0].Text, chunks[0].TokenId, chunks[0].IsFinal), Is.EqualTo(("A", 65, false)));
        Assert.That((chunks[1].Text, chunks[1].GeneratedTokens, chunks[1].IsFinal), Is.EqualTo(("!", 1, true)));
        Assert.That(chunks[1].IsComplete, Is.EqualTo(ending != "limit"));
        Assert.That(chunks[1].Provider, Is.EqualTo("cpu"));
        Assert.That(string.Join(",", probe.Events), Is.EqualTo("decode.65,flush,decoder.dispose,generator.dispose,parameters.dispose"));
    }

    [Test]
    public async Task EmptyFragmentAndStopTextAcrossTokensAreDeliveredWithoutReadingPastTheStop()
    {
        using var sessions = new PrefixSessionCache<IOnnxTokenGenerator>();
        var probe = new OnnxGenerationProbe(1, 2, 3, 4) { Decode = id => id switch { 1 => "", 2 => "áE", 3 => "ND", _ => "late" } };
        var request = Request with { StopSequences = ["END"] };

        var chunks = await CollectAsync(probe.Run(sessions, request));

        Assert.That(chunks, Has.Count.EqualTo(4));
        Assert.That(chunks[0].Text, Is.Empty);
        Assert.That(string.Concat(chunks.Select(chunk => chunk.Text)), Is.EqualTo("áEND"));
        Assert.That((chunks[^1].GeneratedTokens, chunks[^1].IsFinal), Is.EqualTo((3, true)));
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task DecoderFailureReleasesTheSessionBeforeSurfacingWithoutPublishingAFinal(bool failOnFlush)
    {
        using var sessions = new PrefixSessionCache<IOnnxTokenGenerator>();
        var failure = new FormatException("synthetic decoder failure");
        var probe = new OnnxGenerationProbe(65, 66)
        {
            Decode = id => !failOnFlush && id == 66 ? throw failure : ((char)id).ToString(),
            Flush = () => throw failure
        };
        var chunks = new List<GeneratedChunk>();
        try
        {
            await foreach (var chunk in probe.Run(sessions, Cached("a"))) chunks.Add(chunk);
            Assert.Fail("A falha do decodificador precisa chegar ao consumidor.");
        }
        catch (FormatException exception) { Assert.That(exception, Is.SameAs(failure)); }

        Assert.That(chunks, Has.Count.EqualTo(failOnFlush ? 2 : 1));
        Assert.That(chunks.Any(chunk => chunk.IsFinal), Is.False);
        var expected = failOnFlush ? "decode.65,decode.66,flush" : "decode.65,decode.66";
        Assert.That(string.Join(",", probe.Events), Is.EqualTo(expected + ",decoder.dispose,generator.dispose,parameters.dispose"));
        var recovered = new OnnxGenerationProbe(67);
        Assert.That((await CollectAsync(recovered.Run(sessions, Cached("a"))))[0].Text, Is.EqualTo("C"));
    }

    [TestCase("request")]
    [TestCase("session")]
    [TestCase("abandon")]
    public async Task StoppingAnActiveWorkerWaitsForItsDecoderAndLeavesTheOtherSessionIntact(string signal)
    {
        using var sessions = new PrefixSessionCache<IOnnxTokenGenerator>();
        using var cancellation = new CancellationTokenSource();
        using var resume = new ManualResetEventSlim();
        var decoding = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var first = new OnnxGenerationProbe(65, 66, 67)
        {
            Decode = id =>
            {
                if (id != 66) return "A";
                decoding.TrySetResult();
                if (!resume.Wait(Timeout)) throw new TimeoutException();
                return "late";
            }
        };
        var request = Cached("a", signal == "session" ? cancellation.Token : default);
        var reader = first.Run(sessions, request, signal == "request" ? cancellation.Token : default).GetAsyncEnumerator();
        Assert.That(await reader.MoveNextAsync(), Is.True);
        Assert.That(reader.Current.Text, Is.EqualTo("A"));
        await decoding.Task.WaitAsync(Timeout);
        var abandon = signal == "abandon";
        var pending = abandon ? reader.DisposeAsync().AsTask() : (Task)reader.MoveNextAsync().AsTask();
        var other = new OnnxGenerationProbe(88);
        try
        {
            if (!abandon) await cancellation.CancelAsync();
            await first.Terminated.Task.WaitAsync(Timeout);
            Assert.That(pending.IsCompleted, Is.False);
            var next = await CollectAsync(other.Run(sessions, Cached("b"))).WaitAsync(Timeout);
            Assert.That(next[0].Text, Is.EqualTo("X"));
            Assert.That(next[^1].IsFinal, Is.True);
        }
        finally { resume.Set(); }
        if (abandon) await pending.WaitAsync(Timeout);
        else
        {
            Assert.CatchAsync<OperationCanceledException>(async () => await pending.WaitAsync(Timeout));
            await reader.DisposeAsync();
        }

        Assert.That(string.Join(",", first.Events), Is.EqualTo("decode.65,decode.66,terminate,reset,decoder.dispose,generator.dispose,parameters.dispose"));
        Assert.That(other.Events, Does.Not.Contain("generator.dispose"));
        sessions.Dispose();
        Assert.That(other.Events.Count(item => item == "generator.dispose"), Is.EqualTo(1));
        Assert.That(first.Events.Count(item => item == "generator.dispose"), Is.EqualTo(1));
    }

    [TestCase("cancel")]
    [TestCase("abandon")]
    [TestCase("final")]
    public async Task BufferedOutputRespectsCancellationAndKeepsTheCacheOnlyAfterFinalDelivery(string ending)
    {
        using var sessions = new PrefixSessionCache<IOnnxTokenGenerator>();
        using var cancellation = new CancellationTokenSource();
        var probe = new OnnxGenerationProbe(65, 66);
        await using (var reader = probe.Run(sessions, Cached("tab"), cancellation.Token).GetAsyncEnumerator())
        {
            Assert.That(await reader.MoveNextAsync(), Is.True);
            Assert.That(reader.Current.Text, Is.EqualTo("A"));
            await probe.Released.Task.WaitAsync(Timeout);
            if (ending == "cancel")
            {
                await cancellation.CancelAsync();
                Assert.CatchAsync<OperationCanceledException>(async () => { await reader.MoveNextAsync(); });
            }
            else if (ending == "final")
            {
                Assert.That(await reader.MoveNextAsync(), Is.True);
                Assert.That(reader.Current.Text, Is.EqualTo("B"));
                Assert.That(await reader.MoveNextAsync(), Is.True);
                Assert.That(reader.Current.IsFinal, Is.True);
            }
        }

        Assert.That(probe.Events.Contains("generator.dispose"), Is.EqualTo(ending != "final"));
        sessions.Dispose();
        Assert.That(string.Join(",", probe.Events), Is.EqualTo("decode.65,decode.66,flush,decoder.dispose,parameters.dispose,generator.dispose"));
    }

    [TestCase("request")]
    [TestCase("enumerator")]
    [TestCase("session")]
    public async Task CancellationBeforeFirstMoveStopsBeforeAccessingTheModel(string signal)
    {
        using var cancellation = new CancellationTokenSource();
        await using var runtime = new OnnxLocalModelRuntime(fileAccess: new FakeLocalModelFileAccess());
        var request = Request with
        {
            PrefixCache = new PrefixCacheState
            {
                SessionKey = "tab-a",
                Mode = PrefixCacheMode.Reuse,
                SessionLifetime = signal == "session" ? cancellation.Token : default
            }
        };
        var stream = runtime.StreamAsync(request, signal == "request" ? cancellation.Token : default);
        await using var reader = stream.GetAsyncEnumerator(signal == "enumerator" ? cancellation.Token : default);

        await cancellation.CancelAsync();
        var error = Assert.CatchAsync<OperationCanceledException>(async () => { await reader.MoveNextAsync(); });

        Assert.That(error!.CancellationToken.IsCancellationRequested, Is.True);
        Assert.That(runtime.RuntimeInfo, Is.Null);
    }

    /// <summary>A implementação padrão existe para que nada quebre: um pedaço final com o mesmo texto e as medições.</summary>
    [Test]
    public async Task TheDefaultStreamDeliversTheWholeResultAsOneFinalChunk()
    {
        var runtime = new CompletionRuntimeFake
        {
            Handler = (_, _) => Task.FromResult(new ModelGenerationResult("find({ nome: 1 })", 7, TimeSpan.FromMilliseconds(12), "cpu", false, true)
                { TimeToFirstToken = TimeSpan.FromMilliseconds(4) })
        };

        var chunks = new List<GeneratedChunk>();
        // Membro de interface com corpo padrão: o acesso é pela interface, como fazem os consumidores do runtime.
        await foreach (var chunk in ((ILocalModelRuntime)runtime).StreamAsync(Request)) chunks.Add(chunk);

        Assert.That(chunks, Has.Count.EqualTo(1));
        Assert.Multiple(() =>
        {
            Assert.That(chunks[0].Text, Is.EqualTo("find({ nome: 1 })"));
            Assert.That(chunks[0].IsFinal, Is.True);
            Assert.That(chunks[0].GeneratedTokens, Is.EqualTo(7));
            Assert.That(chunks[0].Provider, Is.EqualTo("cpu"));
            Assert.That(chunks[0].IsComplete, Is.False);
            Assert.That(chunks[0].UsedCpuFallback, Is.True);
            Assert.That(chunks[0].TimeToFirstToken, Is.EqualTo(TimeSpan.FromMilliseconds(4)));
            Assert.That(runtime.Generations, Is.EqualTo(1), "O modo padrão faz exatamente uma geração.");
        });
    }

    /// <summary>Cancelar durante a enumeração é cancelamento da geração, não uma falha do runtime.</summary>
    [Test]
    public void TheDefaultStreamPropagatesCancellationWithoutUnobservedFailures()
    {
        using var cancellation = new CancellationTokenSource();
        ILocalModelRuntime runtime = new CompletionRuntimeFake
        {
            Handler = async (_, token) => { await cancellation.CancelAsync(); token.ThrowIfCancellationRequested(); return new("", 0, TimeSpan.Zero, "cpu"); }
        };

        Assert.That(async () => { await foreach (var _ in runtime.StreamAsync(Request, cancellation.Token)) { } },
            Throws.InstanceOf<OperationCanceledException>());
    }

    /// <summary>Abandonar a enumeração do padrão não inicia geração nenhuma além da que já estava em curso.</summary>
    [Test]
    public async Task AbandoningTheDefaultStreamDoesNotStartAnotherGeneration()
    {
        var runtime = new CompletionRuntimeFake();
        await foreach (var _ in ((ILocalModelRuntime)runtime).StreamAsync(Request)) break;
        Assert.That(runtime.Generations, Is.EqualTo(1));
    }

}
