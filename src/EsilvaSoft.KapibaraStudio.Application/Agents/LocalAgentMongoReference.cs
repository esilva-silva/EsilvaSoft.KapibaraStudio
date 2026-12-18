using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;

/// <summary>
/// Offline reference for <c>mongo_reference</c>, read only from the autocomplete's language catalog
/// (<c>mongodb-language.v1.json</c>): no data, no network, no model. A name gives what it is in each place it is used,
/// its short description, its keys or argument shape and an example when the catalog has one; a short description in
/// Portuguese gives up to five names. The catalog is the limit: a name without a description there has none here.
/// </summary>
internal static partial class LocalAgentMongoReference
{
    internal const int MaximumMatches = 5;

    private const SymbolKinds ReferenceKinds = SymbolKinds.QueryOperator | SymbolKinds.ProjectionOperator | SymbolKinds.UpdateOperator |
        SymbolKinds.AggregationStage | SymbolKinds.ExpressionOperator | SymbolKinds.Accumulator | SymbolKinds.WindowOperator |
        SymbolKinds.SearchOperator | SymbolKinds.SearchOption | SymbolKinds.SystemVariable | SymbolKinds.CollectionMethod |
        SymbolKinds.CursorMethod | SymbolKinds.BsonConstructor;

    private static readonly HashSet<string> StopWords = new(StringComparer.Ordinal)
        { "de", "do", "da", "dos", "das", "por", "com", "um", "uma", "os", "as", "em", "no", "na", "para", "que", "como", "the", "and" };

    private static readonly Lazy<IReadOnlyList<CatalogSymbol>> Symbols = new(static () =>
        [.. LanguageDefinition.Default.OfKinds(ReferenceKinds)]);

    /// <summary>The use of a symbol kind, as the model reads it.</summary>
    internal static string Use(SymbolKind kind) => kind switch
    {
        SymbolKind.QueryOperator => "filtro",
        SymbolKind.ProjectionOperator => "projeção",
        SymbolKind.UpdateOperator => "update",
        SymbolKind.AggregationStage => "estágio",
        SymbolKind.ExpressionOperator => "expressão",
        SymbolKind.Accumulator => "acumulador",
        SymbolKind.WindowOperator => "janela",
        SymbolKind.SearchOperator => "operador de $search",
        SymbolKind.SearchOption => "opção de $search",
        SymbolKind.SystemVariable => "variável",
        SymbolKind.CollectionMethod => "método de coleção",
        SymbolKind.CursorMethod => "método de cursor",
        SymbolKind.BsonConstructor => "construtor",
        _ => kind.ToString(),
    };

    /// <summary>Every entry of a name ("$lookup", "lookup" and "LOOKUP" are the same), or null when the catalog has none.</summary>
    internal static JsonObject? Lookup(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        var trimmed = name.Trim();
        var matches = Named(trimmed);
        if (matches.Count == 0 && !trimmed.StartsWith('$')) matches = Named("$" + trimmed);
        if (matches.Count == 0) return null;
        var definition = LanguageDefinition.Default;
        var entries = new JsonArray();
        foreach (var symbol in matches.OrderBy(static symbol => (int)symbol.Kind))
        {
            var entry = new JsonObject { ["use"] = Use(symbol.Kind) };
            if (symbol.Detail.Length > 0) entry["detail"] = symbol.Detail;
            if (symbol.Parameters.Count > 0) entry["args"] = new JsonArray([.. symbol.Parameters.Select(static item => (JsonNode?)item)]);
            else if (symbol.ValueShape is { } shape)
            {
                var keys = definition.Shapes.TryGetValue(shape, out var body)
                    ? body.Keys.Where(static rule => rule.Rule == "Fixed").SelectMany(static rule => rule.Names).Distinct(StringComparer.Ordinal).ToList()
                    : [];
                if (keys.Count > 0) entry["keys"] = new JsonArray([.. keys.Select(static item => (JsonNode?)item)]);
                else entry["value"] = shape;
            }
            if (symbol.ApplicableTypes.Count > 0) entry["types"] = new JsonArray([.. symbol.ApplicableTypes.Select(static item => (JsonNode?)item)]);
            entries.Add(entry);
        }
        var data = new JsonObject { ["name"] = matches[0].Name, ["entries"] = entries };
        if (Example(matches[0]) is { } example) data["example"] = example;
        return data;
    }

    /// <summary>Up to <see cref="MaximumMatches"/> "name: description (use)" lines for a short description.</summary>
    internal static IReadOnlyList<string> Search(string query)
    {
        ArgumentNullException.ThrowIfNull(query);
        var words = Words(query);
        if (words.Count == 0) return [];
        return [.. Symbols.Value
            .GroupBy(static symbol => symbol.Name, StringComparer.Ordinal)
            .Select(group => (Name: group.Key, Symbols: group.ToList(), Score: words.Count(word => group.Any(symbol => Matches(symbol, word)))))
            .Where(static item => item.Score > 0)
            .OrderByDescending(static item => item.Score)
            .ThenBy(static item => item.Symbols.Min(static symbol => Priority(symbol.Kind)))
            .ThenBy(static item => item.Name, StringComparer.Ordinal)
            .Take(MaximumMatches)
            .Select(static item => Line(item.Name, item.Symbols))];
    }

    /// <summary>Names of the catalog closest to an unknown one, for the error's candidates.</summary>
    internal static IReadOnlyList<string> Closest(string name)
    {
        // Operators and stages only ($name, not $$VARIABLE): a constructor or type alias would not be what was meant.
        var wanted = name.Trim().StartsWith('$') ? name.Trim() : "$" + name.Trim();
        return LocalAgentToolGuidance.Closest(wanted, Symbols.Value.Select(static symbol => symbol.Name)
            .Where(static candidate => candidate.StartsWith('$') && !candidate.StartsWith("$$", StringComparison.Ordinal))
            .Distinct(StringComparer.Ordinal));
    }

    private static List<CatalogSymbol> Named(string name)
    {
        var exact = Symbols.Value.Where(symbol => string.Equals(symbol.Name, name, StringComparison.Ordinal)).ToList();
        return exact.Count > 0 ? exact : [.. Symbols.Value.Where(symbol => string.Equals(symbol.Name, name, StringComparison.OrdinalIgnoreCase))];
    }

    private static string Line(string name, List<CatalogSymbol> symbols)
    {
        var detail = symbols.Select(static symbol => symbol.Detail).FirstOrDefault(static detail => detail.Length > 0);
        var uses = string.Join(", ", symbols.Select(static symbol => Use(symbol.Kind)).Distinct(StringComparer.Ordinal));
        return detail is null ? $"{name} ({uses})" : $"{name}: {detail} ({uses})";
    }

    // A word matches the start of a word of the description (agrupar ~ agrupa, mês ~ mes) or part of the name (lookup).
    private static bool Matches(CatalogSymbol symbol, string word)
    {
        var stem = word.Length > 5 ? word[..5] : word;
        return LocalAgentToolV2Run.Fold(symbol.Name).Contains(word, StringComparison.Ordinal) ||
               Words(symbol.Detail).Any(candidate => candidate.StartsWith(stem, StringComparison.Ordinal) || word.StartsWith(candidate, StringComparison.Ordinal) && candidate.Length >= 4);
    }

    private static List<string> Words(string text) =>
        [.. WordPattern().Matches(LocalAgentToolV2Run.Fold(text)).Select(static match => match.Value)
            .Where(static word => word.Length >= 3 && !StopWords.Contains(word)).Distinct(StringComparer.Ordinal)];

    private static int Priority(SymbolKind kind) => kind switch
    {
        SymbolKind.AggregationStage => 0,
        SymbolKind.QueryOperator => 1,
        SymbolKind.ExpressionOperator => 2,
        SymbolKind.Accumulator => 3,
        SymbolKind.UpdateOperator => 4,
        _ => 5,
    };

    // The symbol's own snippet, or a catalog snippet built around it (stage.lookup for $lookup), as plain text.
    private static string? Example(CatalogSymbol symbol)
    {
        var snippet = symbol.Snippet ?? LanguageDefinition.Default.Symbols
            .Where(static candidate => candidate.Kind == SymbolKind.Snippet && candidate.Snippet is not null)
            .Select(static candidate => candidate.Snippet!)
            .FirstOrDefault(body => Plain(body).Contains(symbol.Name + ":", StringComparison.Ordinal) ||
                Plain(body).StartsWith(symbol.Name + "(", StringComparison.Ordinal));
        return snippet is null ? null : Plain(snippet);
    }

    /// <summary>LSP snippet syntax as the text it inserts: placeholders keep their default, empty stops become "…".</summary>
    internal static string Plain(string snippet)
    {
        var text = PlaceholderPattern().Replace(snippet, static match => match.Groups["default"].Success ? match.Groups["default"].Value
            : match.Groups["choice"].Success ? match.Groups["choice"].Value.Split(',')[0] : "…");
        return text.Replace("\\$", "$", StringComparison.Ordinal);
    }

    [GeneratedRegex(@"(?<!\\)\$(?:\{\d+(?::(?<default>[^}]*)|\|(?<choice>[^|]*)\|)?\}|\d+)")]
    private static partial Regex PlaceholderPattern();

    [GeneratedRegex(@"[\p{L}\p{N}$]+")]
    private static partial Regex WordPattern();
}
