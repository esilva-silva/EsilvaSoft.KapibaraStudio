using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Text;

namespace EsilvaSoft.KapibaraStudio.Autocomplete.Core.Syntax;


/// <summary>A compact, immutable, tolerant syntax node. Child spans are always within the parent span.</summary>
public sealed class MongoSyntaxNode
{
    public MongoSyntaxNode(MongoSyntaxNodeKind kind, TextSpan span, IReadOnlyList<MongoSyntaxNode> children = null!, MongoToken? token = null)
    {
        Kind = kind;
        Span = span;
        Children = children is null ? [] : children.ToArray();
        Token = token;
    }

    public MongoSyntaxNodeKind Kind { get; }
    public TextSpan Span { get; }
    public IReadOnlyList<MongoSyntaxNode> Children { get; }
    public MongoToken? Token { get; }

    public IEnumerable<MongoSyntaxNode> Descendants()
    {
        foreach (var child in Children)
        {
            yield return child;
            foreach (var descendant in child.Descendants()) yield return descendant;
        }
    }
}
