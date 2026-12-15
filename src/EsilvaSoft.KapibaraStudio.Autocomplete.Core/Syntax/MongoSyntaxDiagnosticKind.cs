using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Text;

namespace EsilvaSoft.KapibaraStudio.Autocomplete.Core.Syntax;


public enum MongoSyntaxDiagnosticKind : byte
{
    MissingClose, SkippedTokens, Unterminated, DottedKeyRecovery
}
