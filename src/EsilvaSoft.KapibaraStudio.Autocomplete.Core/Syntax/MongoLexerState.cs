using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Text;

namespace EsilvaSoft.KapibaraStudio.Autocomplete.Core.Syntax;


/// <summary>
/// Lexical state at a line boundary. Value equality makes it a cache key: a line with the same text and the same state
/// before it yields the same tokens and the same state after it. <c>default</c> is the state at the start of a document.
/// </summary>
/// <param name="OpenQuote">Quote (<c>"</c>, <c>'</c> or <c>`</c>) of a string still open at the end of the line, or <c>'\0'</c>.</param>
/// <param name="InBlockComment">A <c>/*</c> comment is still open.</param>
/// <param name="SlashIsDivision">The last significant token makes <c>/</c> a division and <c>-</c> a binary minus (no regex or negative literal).</param>
public readonly record struct MongoLexerState(char OpenQuote, bool InBlockComment, bool SlashIsDivision)
{
    /// <summary>The next line starts outside strings, templates and comments.</summary>
    public bool IsCodeContext => OpenQuote == '\0' && !InBlockComment;
}
