using System.Globalization;
using BenchmarkDotNet.Attributes;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.SchemaLearning;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Infrastructure;

namespace EsilvaSoft.KapibaraStudio.Benchmarks.SchemaLearning;

/// <summary>
/// Custo de <see cref="BackgroundSchemaAnalyzer.Analyze"/> por forma de documento, incluindo o caso que estoura os
/// orçamentos estruturais (profundidade 12, 10 000 nós) para medir também o preço do truncamento.
/// </summary>
/// <remarks>
/// O analisador é puro e síncrono e roda no worker único do <see cref="SchemaLearningCoordinator"/>, nunca no
/// despachante da UI — este número é orçamento de fundo, não de tecla.
/// Rodar com <c>dotnet run -c Release --project tests/EsilvaSoft.KapibaraStudio.Benchmarks -- --filter "*SchemaLearning*"</c>.
/// </remarks>
[MemoryDiagnoser]
public class SchemaAnalyzerBenchmarks
{
    private static readonly Guid ProfileId = new("6f2f6d3a-2d6a-4f0e-9d5a-1b2c3d4e5f60");

    private BackgroundSchemaAnalyzer _analyzer = null!;
    private SchemaLearningEnvelope _envelope = null!;
    private string _shapeSummary = "";

    /// <summary>Forma do lote analisado.</summary>
    [Params(LearningDocumentShape.Small, LearningDocumentShape.Medium, LearningDocumentShape.Large, LearningDocumentShape.OverBudget)]
    public LearningDocumentShape Shape { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        _analyzer = new BackgroundSchemaAnalyzer(TimeProvider.System);
        var profile = SyntheticLearningWorkload.Profile(Shape);
        _envelope = SyntheticLearningWorkload.Envelope(SyntheticLearningWorkload.Key(ProfileId), profile, Guid.NewGuid());
        var delta = _analyzer.Analyze(_envelope);
        var bytes = _envelope.Documents.Sum(document => (long)document.Length);
        _shapeSummary = string.Create(CultureInfo.InvariantCulture,
            $"{Shape}: {_envelope.Documents.Count} docs, {bytes} chars, maior doc {_envelope.Documents.Max(document => document.Length)} chars, "
            + $"caminhos previstos {profile.DistinctPathsPerBatch}, campos no delta {delta.Fields.Count}, truncado {delta.IsTruncated}");
    }

    /// <summary>Descreve o lote medido no log do benchmark; sem isso o número não diz o que foi percorrido.</summary>
    [GlobalCleanup]
    public void Report() => Console.WriteLine($"[forma] {_shapeSummary}");

    /// <summary>Um lote inteiro, do JSON ao delta.</summary>
    [Benchmark]
    public int Analyze() => _analyzer.Analyze(_envelope).Fields.Count;
}
