using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Syntax;

namespace EsilvaSoft.KapibaraStudio.Application;

internal static class SplitMongoIdentifier
{
    public static string? FindInsertion(InnerCloserContext document, string candidate)
    {
        var caret = document.Prefix.Length;
        if (caret == 0 || document.Suffix.Length == 0
            || !IsIdentifierPart(document.Prefix[^1]) || !IsIdentifierPart(document.Suffix[0])) return null;

        var text = document.Prefix + document.Suffix;
        var tokens = new List<MongoToken>();
        MongoLexer.Tokenize(text, tokens);
        var index = tokens.FindIndex(token => token.Start < caret && caret < token.End);
        if (index < 0 || tokens[index].Kind != MongoTokenKind.Identifier) return null;

        var identifier = tokens[index];
        var left = text[identifier.Start..caret];
        var right = text[caret..identifier.End];
        var member = index > 0 && text.AsSpan(tokens[index - 1].Start, tokens[index - 1].Length).SequenceEqual(".");
        var insertions = new HashSet<string>(StringComparer.Ordinal);
        foreach (var symbol in LanguageDefinition.Default.Symbols)
        {
            if (!MatchesPosition(symbol.Kind, identifier, left[0] == '$', member)
                || (symbol.Dialects & (EditorDialects.Console | EditorDialects.Mql)) == 0
                || !symbol.Name.StartsWith(left, StringComparison.Ordinal)
                || !symbol.Name.EndsWith(right, StringComparison.Ordinal)
                || symbol.Name.Length < identifier.Length) continue;

            if (symbol.Name.Length == identifier.Length) return null; // The existing token is already known.
            insertions.Add(symbol.Name[left.Length..^right.Length]);
        }

        if (insertions.Count <= 1) return insertions.SingleOrDefault();

        // If several names fit, require the prediction to identify one and to echo its existing tail.
        var matching = insertions.Where(middle => candidate.StartsWith(middle + right, StringComparison.Ordinal)).Take(2).ToArray();
        return matching.Length == 1 ? matching[0] : null;
    }

    private static bool MatchesPosition(SymbolKind kind, MongoToken token, bool dollar, bool member)
    {
        if (dollar && !member && token.Has(MongoTokenTraits.FollowedByColon))
            return kind is SymbolKind.QueryOperator or SymbolKind.UpdateOperator or SymbolKind.ProjectionOperator
                or SymbolKind.AggregationStage or SymbolKind.ExpressionOperator or SymbolKind.Accumulator
                or SymbolKind.WindowOperator;
        if (!token.Has(MongoTokenTraits.FollowedByOpenParenthesis)) return false;
        return member ? kind is SymbolKind.CollectionMethod or SymbolKind.CursorMethod or SymbolKind.DatabaseMethod
            : kind is SymbolKind.BsonConstructor or SymbolKind.GlobalFunction;
    }

    private static bool IsIdentifierPart(char character) => char.IsLetterOrDigit(character) || character is '_' or '$';
}
