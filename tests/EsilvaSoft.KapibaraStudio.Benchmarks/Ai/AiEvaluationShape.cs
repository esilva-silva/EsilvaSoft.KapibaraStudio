using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Context;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Facts;

namespace EsilvaSoft.KapibaraStudio.Benchmarks.Ai;

/// <summary>Família de statement MongoDB de um caso sintético. Define a forma do texto do editor e do pipeline.</summary>
public enum AiEvaluationShape
{
    /// <summary><c>db.col.find({...})</c> — filtro simples, sem pipeline.</summary>
    Filter,
    /// <summary><c>db.col.aggregate([...])</c> — pipeline com estágios decodificados.</summary>
    Aggregation,
    /// <summary><c>db.col.updateMany({...}, {$set: {...}})</c> — filtro mais operadores de atualização.</summary>
    Update
}
