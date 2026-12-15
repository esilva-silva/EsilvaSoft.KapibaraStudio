using System.Globalization;
using BenchmarkDotNet.Attributes;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.SchemaLearning;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Infrastructure;

namespace EsilvaSoft.KapibaraStudio.Benchmarks.SchemaLearning;


/// <summary>
/// Custo de hidratação e de atendimento do <see cref="LearnedSchemaCatalogSource"/>: cache quente (LRU já populado,
/// que é o caminho por tecla) contra cache frio (primeira consulta a um namespace).
/// </summary>
/// <remarks>
/// O repositório aqui é o <see cref="StubLearnedSchemaRepository"/>, em memória: o que se mede é o custo do próprio
/// catálogo — montagem do <c>CollectionSchema</c> e varredura dos filhos —, não o disco. O disco tem seu número
/// próprio em <see cref="LearnedSchemaCommitBenchmarks.ReadNamespace"/>, e a latência frio ponta a ponta é a soma
/// dos dois.
/// </remarks>
[MemoryDiagnoser]
// Cada invocação fria cria uma fonte nova e uma tarefa de hidratação; sem um número fixo de invocações o piloto do
// BenchmarkDotNet dispara dezenas de milhares delas e o caso de 5 000 campos deixa de terminar.
[InvocationCount(1024)]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1001", Justification = "BenchmarkDotNet é dono do ciclo de vida; o cache é liberado no GlobalCleanup.")]
public class LearnedSchemaHydrationBenchmarks
{
    private StubLearnedSchemaRepository _repository = null!;
    private MetadataCache _metadataCache = null!;
    private LearnedSchemaCatalogSource _warm = null!;
    private CatalogQuery _query = null!;
    private List<CatalogCandidate> _sink = null!;

    /// <summary>Caminhos aprendidos no namespace hidratado.</summary>
    [Params(50, 500, 5_000)]
    public int LearnedFields { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        var generation = Guid.NewGuid();
        var profile = ConnectionProfile.Create("bench-aprendido", "mongodb://bench-aprendido") with { SourceGenerationId = generation };
        var key = new LearnedSchemaKey(profile.Id, "Vendas", "Pedidos");
        _repository = new StubLearnedSchemaRepository { Snapshot = SyntheticLearningWorkload.Snapshot(key, LearnedFields, generation) };
        _metadataCache = new MetadataCache(new SyntheticMetadataSource(1, 1));
        _metadataCache.Connect(profile); // Sessão confirmada: o snapshot é servido como evidência normal.
        _query = new CatalogQuery(SymbolKinds.Field, EditorDialects.Console, "campo000")
        {
            Connection = profile,
            Database = "Vendas",
            Collection = "Pedidos"
        };
        _sink = new List<CatalogCandidate>(_query.MaximumCandidates);
        _warm = new LearnedSchemaCatalogSource(_repository, _metadataCache);
        DrainHydration(_warm, _query, _sink);
    }

    [GlobalCleanup]
    public void Cleanup() => _metadataCache.Dispose();

    /// <summary>Consulta com o LRU já populado: o caminho que corre por tecla, sem I/O nenhuma.</summary>
    [Benchmark(Baseline = true)]
    public int WarmCollect()
    {
        _sink.Clear();
        _warm.Collect(_query, _sink, CancellationToken.None);
        return _sink.Count;
    }

    /// <summary>
    /// Primeira consulta a um namespace ainda não cacheado. Deve devolver <c>Loading</c> imediatamente: o contrato
    /// é que a hidratação nunca acontece na thread que chama.
    /// </summary>
    [Benchmark]
    public int ColdFirstCall()
    {
        _sink.Clear();
        var source = new LearnedSchemaCatalogSource(_repository, _metadataCache);
        return (int)source.Collect(_query, _sink, CancellationToken.None);
    }

    /// <summary>
    /// Cache frio ponta a ponta: da primeira consulta até o namespace ficar servível. Inclui a espera pela tarefa de
    /// hidratação, portanto é latência percebida pela lista de autocomplete, não tempo de CPU da thread chamadora.
    /// </summary>
    [Benchmark]
    public int ColdHydration()
    {
        var source = new LearnedSchemaCatalogSource(_repository, _metadataCache);
        return DrainHydration(source, _query, _sink);
    }

    private static int DrainHydration(LearnedSchemaCatalogSource source, CatalogQuery query, List<CatalogCandidate> sink)
    {
        var spin = new SpinWait();
        while (true)
        {
            sink.Clear();
            if (source.Collect(query, sink, CancellationToken.None) != CatalogCompleteness.Loading) return sink.Count;
            // SpinOnce(-1) nunca escala para Thread.Sleep(1): com o sleep, a medição do frio vira a resolução do
            // temporizador do Windows (~15,6 ms) em vez do custo real da hidratação.
            spin.SpinOnce(sleep1Threshold: -1);
        }
    }
}
