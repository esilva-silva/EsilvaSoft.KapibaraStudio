using System.Runtime.InteropServices;

namespace EsilvaSoft.KapibaraStudio.Benchmarks.Ai;


/// <summary>Recorte do relatório por categoria, para ver se um formato só é bom em metade do dataset.</summary>
public sealed record AiEvaluationSegment
{
    /// <summary>Dimensão do recorte (<c>shape</c>, <c>schemaSize</c>, <c>lookup</c>, <c>learnedSchema</c>).</summary>
    public required string Dimension { get; init; }

    /// <summary>Valor da dimensão.</summary>
    public required string Value { get; init; }

    /// <summary>Casos no recorte.</summary>
    public required int Cases { get; init; }

    /// <summary>Tokens de prompt no recorte.</summary>
    public required AiMetricSummary PromptTokens { get; init; }

    /// <summary>Latência total (seleção + montagem) no recorte, em microssegundos.</summary>
    public required AiMetricSummary TotalMicroseconds { get; init; }

    /// <summary>Casos do recorte que precisariam de corte.</summary>
    public required int BudgetOverflowCases { get; init; }
}
