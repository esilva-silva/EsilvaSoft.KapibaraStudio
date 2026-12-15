using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Text;

namespace EsilvaSoft.KapibaraStudio.Autocomplete.Core.Syntax;

/// <summary>Trabalho realizado por esta chamada de <see cref="TokenCache.GetOrLex"/>.</summary>
public enum TokenCacheLexKind : byte
{
    /// <summary>Os tokens da versão pedida já estavam em cache; nada foi lexificado nem lido do documento.</summary>
    Reused,
    /// <summary>O documento foi lido e lexificado, e o resultado ficou em cache como versão corrente.</summary>
    Lexed,
    /// <summary>
    /// O documento foi lido e lexificado só para este consumidor: a versão pedida já foi superada, então o
    /// resultado é correto para ela mas não substitui o cache da versão mais nova.
    /// </summary>
    Superseded
}
