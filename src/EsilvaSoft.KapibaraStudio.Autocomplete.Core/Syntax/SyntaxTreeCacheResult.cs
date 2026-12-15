using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Text;

namespace EsilvaSoft.KapibaraStudio.Autocomplete.Core.Syntax;


/// <summary>
/// Árvore da versão solicitada, ou null quando superada. O consumidor ainda precisa conferir seu stamp
/// antes de aplicar na UI: uma versão pode mudar depois que esta chamada retorna.
/// </summary>
public sealed record SyntaxTreeCacheResult(
    TextSnapshotVersion Version, MongoLexerMode Mode, MongoSyntaxTree? Tree, SyntaxTreeParseKind ParseKind)
{
    public bool IsSuperseded => Tree is null;
    public bool IsReused => Tree is not null && ParseKind == SyntaxTreeParseKind.None;
}
