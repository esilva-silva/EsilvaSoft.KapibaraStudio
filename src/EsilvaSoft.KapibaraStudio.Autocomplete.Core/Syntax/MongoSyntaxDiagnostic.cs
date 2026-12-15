using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Text;

namespace EsilvaSoft.KapibaraStudio.Autocomplete.Core.Syntax;


public readonly record struct MongoSyntaxDiagnostic(
    MongoSyntaxDiagnosticKind Kind, TextSpan Span, string Message);
