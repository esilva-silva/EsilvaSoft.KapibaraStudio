using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Text;

namespace EsilvaSoft.KapibaraStudio.Autocomplete.Core.Syntax;

/// <summary>Lexical category only; MongoDB meaning (stage, operator, namespace, property) is assigned by consumers.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1720", Justification = "String is the lexical category name, not a variable type prefix.")]
public enum MongoTokenKind : byte
{
    Identifier, String, Template, Number, Regex, LineComment, BlockComment, Punctuation, Operator
}
