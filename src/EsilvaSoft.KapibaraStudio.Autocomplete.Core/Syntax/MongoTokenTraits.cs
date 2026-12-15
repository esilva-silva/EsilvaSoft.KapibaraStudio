using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Text;

namespace EsilvaSoft.KapibaraStudio.Autocomplete.Core.Syntax;


[Flags]
public enum MongoTokenTraits : byte
{
    None = 0,
    /// <summary>String, template, block comment or regex whose closing delimiter is not on this line.</summary>
    Unterminated = 1,
    /// <summary>Continues a string, template or block comment opened on a previous line.</summary>
    Continuation = 2,
    /// <summary>Identifier, string or template whose next non-white character on the same line is ':'.</summary>
    FollowedByColon = 4,
    /// <summary>Identifier whose next non-white character on the same line is '('.</summary>
    FollowedByOpenParenthesis = 8,
}
