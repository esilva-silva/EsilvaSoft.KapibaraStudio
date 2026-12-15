using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Text;

namespace EsilvaSoft.KapibaraStudio.Autocomplete.Core.Syntax;

/// <summary>Trabalho realizado por esta chamada, inclusive quando seu resultado foi descartado.</summary>
public enum SyntaxTreeParseKind : byte
{
    None,
    Full,
    /// <summary>Reparse incremental da árvore, mantendo nós de statements não afetados.</summary>
    Incremental
}
