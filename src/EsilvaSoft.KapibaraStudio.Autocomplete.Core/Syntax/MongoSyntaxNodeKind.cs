using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Text;

namespace EsilvaSoft.KapibaraStudio.Autocomplete.Core.Syntax;

[System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1720", Justification = "Object is a syntax category, not a type name in an API.")]
public enum MongoSyntaxNodeKind : byte
{
    Document, Statement, Token, Object, Array, Group, OpaqueStatement
}
