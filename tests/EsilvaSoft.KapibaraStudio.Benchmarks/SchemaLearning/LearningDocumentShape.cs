using System.Globalization;
using System.Text;
using EsilvaSoft.KapibaraStudio.Application.SchemaLearning;

namespace EsilvaSoft.KapibaraStudio.Benchmarks.SchemaLearning;

/// <summary>
/// Forma do documento sintético medido pelos benchmarks da Fase L, nomeada pelos limites de
/// <see cref="BackgroundSchemaAnalyzer"/> que ela exercita.
/// </summary>
public enum LearningDocumentShape
{
    /// <summary>Poucos campos, dois níveis: o documento típico de uma coleção pequena.</summary>
    Small,

    /// <summary>Dezenas de campos por documento, cinco níveis e um array pequeno.</summary>
    Medium,

    /// <summary>Profundidade 12 exata e ~9,6 mil caminhos distintos por lote: encosta nos limites sem estourar.</summary>
    Large,

    /// <summary>Profundidade 14 e mais de 10 000 caminhos distintos: mede o custo do truncamento.</summary>
    OverBudget
}
