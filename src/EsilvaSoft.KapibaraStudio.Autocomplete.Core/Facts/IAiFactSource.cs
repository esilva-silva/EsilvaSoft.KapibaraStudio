using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Completion;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Context;
using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.Autocomplete.Core.Facts;


/// <summary>
/// Fonte adicional de fatos. É o ponto de extensão do schema aprendido: quem tiver acesso a ele implementa esta
/// interface na sua própria camada, e o seletor continua sem conhecer a origem além do <see cref="Origin"/> que a
/// fonte declara. Implementações precisam ser síncronas, offline e determinísticas, como o resto de <c>Facts/</c>.
/// </summary>
public interface IAiFactSource
{
    /// <summary>Proveniência que esta fonte declara; o seletor descarta fatos que não a respeitem.</summary>
    AiFactOrigin Origin { get; }

    /// <summary>Categorias que a fonte sabe produzir.</summary>
    AiFactKind ProvidedKinds { get; }

    /// <summary>
    /// Acrescenta fatos de <paramref name="scope"/> a <paramref name="facts"/>. Chamada uma vez por escopo permitido;
    /// a fonte nunca decide sozinha quais coleções entram.
    /// </summary>
    void Collect(AiFactRequest request, AiFactScope scope, ICollection<AiFact> facts, CancellationToken cancellationToken);
}
