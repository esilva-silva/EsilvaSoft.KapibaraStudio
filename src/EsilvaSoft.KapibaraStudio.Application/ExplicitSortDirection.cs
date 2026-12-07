using System.Text.RegularExpressions;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Context;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Syntax;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Text;

namespace EsilvaSoft.KapibaraStudio.Application;

internal static partial class ExplicitSortDirection
{
    // The resolver normally receives the tab database for the implicit `db` root. Only the chain shape matters here.
    private static readonly NamespaceTarget ImplicitDatabase = new(null, "db", null, NamespaceTargetConfidence.TabDefault);

    public static string? Correct(InnerCloserContext document, string candidate)
    {
        if (candidate.Trim() is not ("1" or "-1")
            || !document.Prefix.AsSpan().TrimEnd().EndsWith(":", StringComparison.Ordinal)
            || !document.Suffix.AsSpan().TrimStart().StartsWith("}", StringComparison.Ordinal)
            || document.Prefix.Length + (long)document.Suffix.Length > NamespaceTargetResolver.MaximumDocumentLength)
            return null;

        var text = document.Prefix + document.Suffix;
        var caret = document.Prefix.Length;
        var tree = new TolerantParser().Parse(new StringTextSnapshot(text));
        var statement = tree.Root.Children.FirstOrDefault(node => node.Span.Contains(caret));
        if (statement is null || statement.Children.Count < 2
            || statement.Children[0].Token is not { Kind: MongoTokenKind.LineComment } comment
            || statement.Children[1].Token is not { IsComment: false } firstCode) return null;

        // Only a standalone comment on the immediately preceding line belongs to this statement.
        var commentLineStart = comment.Start == 0 ? 0 : text.LastIndexOf('\n', comment.Start - 1) + 1;
        var commentText = text.AsSpan(comment.Start, comment.Length).TrimEnd();
        var gapStart = comment.Start + commentText.Length;
        var gap = text.AsSpan(gapStart, firstCode.Start - gapStart);
        if (!text.AsSpan(commentLineStart, comment.Start - commentLineStart).Trim().IsEmpty
            || !gap.Trim().IsEmpty || gap.Count('\n') != 1) return null;

        var instruction = SortDirective().Match(commentText[2..].TrimStart().ToString());
        if (!instruction.Success) return null;

        // An empty value in a single-field object is the only slot this statement-level directive can constrain.
        var tokens = tree.Tokens;
        var index = 0;
        while (index < tokens.Count && tokens[index].Start < caret) index++;
        if (index < 3 || TokenText(text, tokens[index - 3]) != "{"
            || tokens[index - 2].Kind is not (MongoTokenKind.Identifier or MongoTokenKind.String)
            || TokenText(text, tokens[index - 1]) != ":") return null;

        var field = instruction.Groups["field"];
        if (field.Success && !string.Equals(field.Value, TokenText(text, tokens[index - 2]).Trim('\'', '"'),
                StringComparison.OrdinalIgnoreCase)) return null;

        if (NamespaceTargetResolver.Resolve(text, tokens, caret, ImplicitDatabase).Collection is null
            || ShapeWalker.Walk(text, tokens, caret, CompletionCursorRole.PropertyValue).ValueShape != "SortDirection") return null;

        return instruction.Groups["ascending"].Success ? "1" : "-1";
    }

    private static string TokenText(string text, MongoToken token) => text[token.Start..token.End];

    [GeneratedRegex(@"\A(?:sort|order|ordenar|ordene|ordena)"
        + @"(?:\s+(?:by|por)\s+(?<field>[\p{L}_][\p{L}\p{N}_.-]*))?"
        + @"\s+(?:(?:in|em|en)\s+(?:ordem\s+|orden\s+)?)?"
        + @"(?:(?<ascending>ascending|ascendente|crescente|asc)|descending|descendente|decrescente|desc)"
        + @"(?:\s+order)?[.!]?\z", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex SortDirective();
}
