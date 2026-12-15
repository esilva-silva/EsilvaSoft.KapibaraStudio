using System.Globalization;
using BenchmarkDotNet.Attributes;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.SchemaLearning;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Infrastructure;

namespace EsilvaSoft.KapibaraStudio.Benchmarks.SchemaLearning;


/// <summary>
/// Custo do commit real em LiteDB por tamanho de delta, no arquivo temporário de um banco de verdade — a transação
/// curta que o worker de aprendizado executa depois de cada análise.
/// </summary>
/// <remarks>
/// O namespace já existe quando a medição começa, então o que se mede é a atualização (ler, somar, regravar o
/// documento único do namespace), que é o caminho comum, e não a inserção inicial.
/// </remarks>
[MemoryDiagnoser]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1001", Justification = "BenchmarkDotNet é dono do ciclo de vida; o repositório é liberado no GlobalCleanup.")]
public class LearnedSchemaCommitBenchmarks
{
    private static readonly Guid ProfileId = new("6f2f6d3a-2d6a-4f0e-9d5a-1b2c3d4e5f61");

    /// <summary>
    /// Deltas pré-construídos com BatchIds distintos. São mais que os 64 de <c>RecentBatchIdCapacity</c>, portanto
    /// ao dar a volta o identificador já saiu da janela de dedupe e o commit volta a ser aplicado de verdade, em vez
    /// de virar o atalho de idempotência.
    /// </summary>
    private const int DeltaPoolSize = 128;

    private string _directory = "";
    private LiteDbConnectionProfileRepository _repository = null!;
    private SchemaObservationDelta[] _deltas = [];
    private LearnedSchemaKey _key;
    private int _next;

    /// <summary>Caminhos distintos no delta comitado.</summary>
    [Params(8, 64, 512)]
    public int Fields { get; set; }

    [GlobalSetup]
    public async Task SetupAsync()
    {
        _directory = Path.Combine(Path.GetTempPath(), "slop-bench-schema-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_directory);
        _repository = new LiteDbConnectionProfileRepository(Path.Combine(_directory, "workspace.db"));
        _key = SyntheticLearningWorkload.Key(ProfileId);
        _deltas = new SchemaObservationDelta[DeltaPoolSize];
        for (var index = 0; index < _deltas.Length; index++)
            _deltas[index] = SyntheticLearningWorkload.Delta(_key, Fields, Guid.NewGuid());
        // O namespace precisa existir antes da primeira medição, senão a primeira invocação mediria a inserção.
        await _repository.ApplyAsync(SyntheticLearningWorkload.Delta(_key, Fields, Guid.NewGuid()), CancellationToken.None);
    }

    [GlobalCleanup]
    public void Cleanup()
    {
        _repository.Dispose();
        try
        {
            Directory.Delete(_directory, recursive: true);
        }
        catch (IOException)
        {
            // Um arquivo ainda preso pelo sistema de arquivos não invalida a medição; o diretório é temporário.
        }
        catch (UnauthorizedAccessException)
        {
        }
    }

    /// <summary>Uma transação curta de commit de delta.</summary>
    [Benchmark]
    public async Task<long> ApplyDelta()
    {
        var delta = _deltas[_next++ % DeltaPoolSize];
        var result = await _repository.ApplyAsync(delta, CancellationToken.None);
        return result.Revision;
    }

    /// <summary>
    /// Leitura do namespace inteiro do disco: é exatamente a I/O que a hidratação do catálogo faz em segundo plano,
    /// medida aqui isolada do custo de montar o <c>CollectionSchema</c>.
    /// </summary>
    [Benchmark]
    public async Task<int> ReadNamespace()
    {
        var result = await _repository.ReadAvailabilityAsync(_key, CancellationToken.None);
        return result.Snapshot?.Fields.Count ?? 0;
    }
}
