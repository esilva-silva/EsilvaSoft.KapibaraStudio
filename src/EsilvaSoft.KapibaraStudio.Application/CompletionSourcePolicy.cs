using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;
using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.Application;

/// <summary>
/// Política do autocomplete determinístico. Somente Dictionary é reconhecido pelo serviço do editor.
/// Ai e MayLoadModel permanecem no contrato para compatibilidade de chamadores antigos, mas nunca autorizam inferência.
/// </summary>
/// <param name="Dictionary">Dicionário lexical local pode responder.</param>
/// <param name="Ai">Legado ignorado pelo serviço do editor.</param>
/// <param name="MayLoadModel">Legado ignorado: completar no editor nunca carrega modelo.</param>
public readonly record struct CompletionSourcePolicy(bool Dictionary, bool Ai, bool MayLoadModel)
{
    /// <summary>Política legada irrestrita; o serviço atual usa somente o dicionário.</summary>
    public static CompletionSourcePolicy All { get; } = new(true, true, true);

    /// <summary>Nenhuma origem habilitada: não há o que pedir.</summary>
    public bool None => !Dictionary && !Ai;
}
