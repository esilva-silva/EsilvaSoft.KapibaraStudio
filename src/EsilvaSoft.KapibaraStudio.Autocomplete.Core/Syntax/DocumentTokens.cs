using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Text;

namespace EsilvaSoft.KapibaraStudio.Autocomplete.Core.Syntax;


/// <summary>
/// Texto e tokens de uma versão de documento. <see cref="Text"/> é exatamente o texto de onde
/// <see cref="Tokens"/> saíram, para que índices de token e substrings nunca venham de versões diferentes.
/// </summary>
public sealed record DocumentTokens(
    TextSnapshotVersion Version, MongoLexerMode Mode, string Text, IReadOnlyList<MongoToken> Tokens, TokenCacheLexKind LexKind);
