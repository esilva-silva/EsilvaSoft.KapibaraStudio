using System.Globalization;
using System.Text;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Facts;
using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.Application.AiContext.Experimental;

/// <summary>
/// Catálogo dos formatos experimentais implementados por este build.
/// </summary>
/// <remarks>
/// Existe para teste e relatório, não para produção: é uma lista de instâncias, não um registro. Nenhum consumidor de
/// produção a lê, e nada aqui é injetado por DI — ver <see cref="ExperimentalContextContract"/>.
/// </remarks>
public static class ExperimentalContextContracts
{
    /// <summary>Os quatro formatos do lote A34b, em ordem ordinal de <see cref="IAiContextContract.ContractId"/>.</summary>
    public static IReadOnlyList<ExperimentalContextContract> All { get; } =
    [
        FewShotContextContract.Instance,
        JsonContextContract.Instance,
        MinimalContextContract.Instance,
        SectionsContextContract.Instance
    ];
}
