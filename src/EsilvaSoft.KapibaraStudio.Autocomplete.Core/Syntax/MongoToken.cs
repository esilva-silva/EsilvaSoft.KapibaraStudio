using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Text;

namespace EsilvaSoft.KapibaraStudio.Autocomplete.Core.Syntax;


public readonly record struct MongoToken(int Start, int Length, MongoTokenKind Kind, MongoTokenTraits Traits)
{
    public int End => Start + Length;
    public TextSpan Span => new(Start, Length);
    public bool IsTerminated => (Traits & MongoTokenTraits.Unterminated) == 0;
    public bool IsComment => Kind is MongoTokenKind.LineComment or MongoTokenKind.BlockComment;
    public bool Has(MongoTokenTraits flags) => (Traits & flags) == flags;
}
