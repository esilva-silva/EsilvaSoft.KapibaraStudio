using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.AiContext.Experimental;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Facts;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Text;
using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.UnitTests.AiContext.Experimental;

/// <summary>
/// Um caso do corpus experimental. Quando <see cref="Snapshot"/> existe, a entrada vem da projeção da aba capturada
/// e o mesmo caso também prova que os dois caminhos de <c>Build</c> (aba e entrada direta) coincidem; quando não
/// existe, a entrada é montada à mão para alcançar formas que a projeção não produz (fato aprendido, detalhe com
/// quebra de linha, janela truncada).
/// </summary>
public sealed record ExperimentalContextCase(string Id, AutocompleteSettings Settings, Func<ExperimentalContextInput> Resolve,
    AutocompleteContextSnapshot? Snapshot = null)
{
    public override string ToString() => Id;
}
