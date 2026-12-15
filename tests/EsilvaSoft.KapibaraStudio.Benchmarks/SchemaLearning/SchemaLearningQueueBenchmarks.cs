using System.Globalization;
using BenchmarkDotNet.Attributes;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.SchemaLearning;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Infrastructure;

namespace EsilvaSoft.KapibaraStudio.Benchmarks.SchemaLearning;


/// <summary>
/// Vazão e descarte do <see cref="SchemaLearningCoordinator"/> sob rajada: a mesma produção rápida contra uma fila
/// que drena (commit instantâneo) e contra uma fila que satura (commit lento de propósito).
/// </summary>
/// <remarks>
/// O repositório é o <see cref="StubLearnedSchemaRepository"/> com latência artificial: o objetivo é medir a fila e
/// a política de descarte, não o disco, e um teto de I/O real tornaria o resultado dependente do estado do SSD.
/// Cada invocação mede o ciclo inteiro — criar o coordenador, produzir a rajada e drenar o que foi aceito — porque é
/// a rajada, e não uma chamada isolada de <c>TryEnqueue</c>, que expõe o descarte.
/// <para>
/// A métrica que interessa aqui é a impressa por <see cref="Report"/> (aceitos × descartados), não a média de tempo:
/// com latência artificial, a drenagem é dominada pela granularidade do temporizador do Windows (~15,6 ms por
/// <c>Task.Delay</c>), e a média passa a medir o relógio, não a fila.
/// </para>
/// </remarks>
[MemoryDiagnoser]
// Uma invocação é uma rajada inteira com drenagem: dezenas de milissegundos cada. O número de invocações é fixo
// para o tempo total ser previsível em vez de decidido pelo piloto.
[InvocationCount(16)]
public class SchemaLearningQueueBenchmarks
{
    private static readonly Guid ProfileId = new("6f2f6d3a-2d6a-4f0e-9d5a-1b2c3d4e5f62");
    private static readonly TimeSpan DrainTimeout = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan ForceTimeout = TimeSpan.FromSeconds(1);

    private BackgroundSchemaAnalyzer _analyzer = null!;
    private SchemaLearningEnvelope _envelope = null!;
    private string _lastOutcome = "";

    /// <summary>Envelopes produzidos na rajada, sem pausa entre eles.</summary>
    [Params(64, 512)]
    public int Burst { get; set; }

    /// <summary>Latência artificial de cada commit; 0 é a fila que drena, 2 ms é a fila que satura.</summary>
    [Params(0, 2)]
    public int CommitLatencyMilliseconds { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        _analyzer = new BackgroundSchemaAnalyzer(TimeProvider.System);
        // Envelope pequeno de propósito: o custo da análise tem benchmark próprio e aqui só mascararia a fila.
        _envelope = SyntheticLearningWorkload.Envelope(
            SyntheticLearningWorkload.Key(ProfileId),
            SyntheticLearningWorkload.Profile(LearningDocumentShape.Small),
            Guid.NewGuid());
    }

    /// <summary>Publica aceitos/descartados da última rajada; o tempo médio sozinho não mostra a taxa de descarte.</summary>
    [GlobalCleanup]
    public void Report() => Console.WriteLine($"[fila] {_lastOutcome}");

    /// <summary>Rajada inteira: produção síncrona, descarte contabilizado e drenagem do que foi aceito.</summary>
    [Benchmark]
    public async Task<long> EnqueueBurst()
    {
        var repository = new StubLearnedSchemaRepository { CommitLatency = TimeSpan.FromMilliseconds(CommitLatencyMilliseconds) };
        var coordinator = new SchemaLearningCoordinator(_analyzer, repository);
        var accepted = 0;
        for (var index = 0; index < Burst; index++)
            if (coordinator.TryEnqueue(_envelope)) accepted++;

        await coordinator.StopAsync(DrainTimeout, ForceTimeout);
        _lastOutcome = string.Create(CultureInfo.InvariantCulture,
            $"rajada {Burst}, commit {CommitLatencyMilliseconds} ms: aceitos {accepted}, descartados {coordinator.DroppedCount}, "
            + $"processados {coordinator.ProcessedCount}, falhos {coordinator.FailedCount}");
        await coordinator.DisposeAsync();
        return coordinator.DroppedCount;
    }
}
