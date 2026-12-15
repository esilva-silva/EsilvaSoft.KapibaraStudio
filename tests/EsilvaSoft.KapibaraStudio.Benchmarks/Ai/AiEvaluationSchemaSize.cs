using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Context;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Facts;

namespace EsilvaSoft.KapibaraStudio.Benchmarks.Ai;


/// <summary>Faixa de tamanho do schema da coleção alvo, em número de campos publicados pelo catálogo.</summary>
public enum AiEvaluationSchemaSize
{
    /// <summary>12 campos.</summary>
    Small,
    /// <summary>80 campos.</summary>
    Medium,
    /// <summary>400 campos.</summary>
    Large
}
