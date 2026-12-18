using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Context;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Syntax;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Text;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;

/// <summary>One problem found in a query: where (UTF-16 offset), what kind, the name it is about and, when one is clear, a fix.</summary>
internal sealed record LocalAgentQueryIssue(int Position, string Kind, string Message, string? Fix = null);

/// <summary>
/// Local, deterministic check of a query for <c>validate_query</c>, without running anything: no Jint, driver or explain.
/// It reuses the autocomplete's own reading of the code, so the agent and the editor agree on what a position means:
/// <see cref="TolerantParser"/> for syntax, <see cref="ShapeWalker"/> for what a key may be at its position (stage, query
/// operator, field path), the language catalog for the known names and <see cref="PipelineStageReader"/> with
/// <see cref="PipelineInfo"/> for the fields each stage leaves to the next ones. Unknown names are reported only when the
/// catalog is sure; field paths only when the schema and the position are known. No issue means nothing detectable here,
/// never that the query is right or efficient.
/// </summary>
internal static class LocalAgentQueryValidator
{
    /// <summary>Keys and field references checked per call; past it the rest is not checked.</summary>
    internal const int MaximumChecks = 2_000;

    private const SymbolKinds OperatorKinds = SymbolKinds.QueryOperator | SymbolKinds.ProjectionOperator | SymbolKinds.UpdateOperator |
        SymbolKinds.AggregationStage | SymbolKinds.ExpressionOperator | SymbolKinds.Accumulator | SymbolKinds.WindowOperator |
        SymbolKinds.SearchOperator | SymbolKinds.SearchOption;

    // Stages whose inner fields belong to another collection or another pipeline: field paths inside them are not checked.
    private static readonly HashSet<string> OtherScopeStages = new(StringComparer.Ordinal) { "$lookup", "$facet", "$unionWith", "$graphLookup" };
    private static readonly HashSet<string> FirstOnlyStages = new(StringComparer.Ordinal)
        { "$geoNear", "$search", "$searchMeta", "$vectorSearch", "$collStats", "$indexStats", "$documents", "$changeStream" };
    private static readonly HashSet<string> LastOnlyStages = new(StringComparer.Ordinal) { "$out", "$merge" };
    private static readonly HashSet<string> FieldKeyShapes = new(StringComparer.Ordinal) { "Filter", "Sort", "IndexKeys" };
    private static readonly HashSet<string> FieldReferenceShapes = new(StringComparer.Ordinal) { "Expression", "FieldReference", "UnwindBody", "ProjectionValue", "Any" };

    // Extended JSON wrappers are not operators in a shell query: the shell constructor is the fix.
    private static readonly Dictionary<string, string> ExtendedJson = new(StringComparer.Ordinal)
    {
        ["$oid"] = "ObjectId(\"...\")", ["$date"] = "ISODate(\"...\")", ["$numberDecimal"] = "NumberDecimal(\"...\")",
        ["$numberLong"] = "NumberLong(\"...\")", ["$numberInt"] = "NumberInt(...)", ["$numberDouble"] = "número sem aspas",
        ["$binary"] = "BinData(...)", ["$uuid"] = "UUID(\"...\")", ["$timestamp"] = "Timestamp(...)",
        ["$regularExpression"] = "/padrão/",
    };

    private static readonly Lazy<Catalog> Known = new(static () => new(LanguageDefinition.Default));

    private sealed class Catalog
    {
        public Catalog(LanguageDefinition definition)
        {
            Definition = definition;
            Operators = definition.OfKinds(OperatorKinds).GroupBy(static symbol => symbol.Name, StringComparer.Ordinal)
                .ToDictionary(static group => group.Key, static group => group.Aggregate(SymbolKinds.None, static (all, symbol) => all | symbol.Kind.ToFlag()),
                    StringComparer.Ordinal);
        }

        public LanguageDefinition Definition { get; }
        public Dictionary<string, SymbolKinds> Operators { get; }

        public IEnumerable<string> Named(SymbolKinds kinds) => Operators.Where(item => (item.Value & kinds) != 0).Select(static item => item.Key);
    }

    /// <summary>
    /// The database and collection the code names (<c>db.pedidos</c>, <c>db.getCollection("pedidos")</c>,
    /// <c>db.getSiblingDB("x").pedidos</c>), if it names a collection; <c>db</c> is <paramref name="tabDatabase"/>.
    /// </summary>
    internal static (string? Database, string? Collection) Target(string code, string? tabDatabase)
    {
        ArgumentNullException.ThrowIfNull(code);
        if (code.Length > NamespaceTargetResolver.MaximumDocumentLength) return (null, null);
        // The resolver needs a database for db; a placeholder stands for an unknown one and is never returned.
        const string Unknown = "\u0000";
        var tab = new NamespaceTarget(null, tabDatabase ?? Unknown, null, NamespaceTargetConfidence.TabDefault);
        var tokens = Tokens(code);
        // The first statement that resolves to a collection: the caret right after its first call that has one.
        for (var i = 0; i < tokens.Count; i++)
        {
            if (Text(code, tokens, i) != "(") continue;
            var target = NamespaceTargetResolver.Resolve(code, tokens, tokens[i].End, tab);
            if (target.Collection is not null) return (target.Database == Unknown ? null : target.Database, target.Collection);
        }
        return (null, null);
    }

    /// <summary>The issues of <paramref name="code"/>, in source order. Field paths are checked only with a schema.</summary>
    internal static IReadOnlyList<LocalAgentQueryIssue> Validate(string code, CollectionSchema? schema, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(code);
        var catalog = Known.Value;
        var tree = new TolerantParser().Parse(new StringTextSnapshot(code), cancellationToken: cancellationToken);
        var tokens = tree.Tokens.Where(static token => !token.IsComment).ToList();
        var issues = new List<LocalAgentQueryIssue>();
        // DottedKeyRecovery marks every member access (db.pedidos), so unquoted dotted keys are found below instead.
        foreach (var diagnostic in tree.Diagnostics.Where(static diagnostic => diagnostic.Kind != MongoSyntaxDiagnosticKind.DottedKeyRecovery))
            issues.Add(new(diagnostic.Span.Start, diagnostic.Kind.ToString(), diagnostic.Message));

        var rootShape = tokens.Count == 0 ? null : Text(code, tokens, 0) switch { "[" => "Pipeline", "{" => "Filter", _ => null };
        var dialect = rootShape == "Pipeline" ? EditorDialects.AggregationJson : EditorDialects.Console;
        var root = schema is null ? null : PipelineInfo.From(schema);
        var checks = 0;
        for (var i = 0; i < tokens.Count && checks < MaximumChecks; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var token = tokens[i];
            if (token.Kind is not (MongoTokenKind.Identifier or MongoTokenKind.String)) continue;
            var isKey = i + 1 < tokens.Count && Text(code, tokens, i + 1) == ":";
            var name = Unquote(Text(code, tokens, i));
            if (isKey && token.Kind == MongoTokenKind.Identifier && i > 0 && Text(code, tokens, i - 1) == ".")
            {
                // cliente.email: 1 is a syntax error in the shell: the path needs quotes. The whole path is reported once.
                var first = i;
                while (first >= 2 && Text(code, tokens, first - 1) == "." && tokens[first - 2].Kind == MongoTokenKind.Identifier) first -= 2;
                var path = code[tokens[first].Start..token.End];
                issues.Add(new(tokens[first].Start, "UnquotedPath", path, "\"" + path + "\""));
                continue;
            }
            if (isKey)
            {
                checks++;
                var walk = ShapeWalker.Walk(code, tokens, token.Start, CompletionCursorRole.PropertyKey, catalog.Definition, rootShape, cancellationToken);
                if (name.StartsWith('$')) Operator(issues, catalog, token.Start, name, walk);
                else if (root is not null && (walk.ShapeId is { } shape && FieldKeyShapes.Contains(shape) || Owner(code, tokens, i) == "$sort") &&
                         !IsPositional(name))
                    Field(issues, code, tokens, i, name, root, dialect, catalog.Definition, cancellationToken);
            }
            else if (token.Kind == MongoTokenKind.String && root is not null && name.Length > 1 && name[0] == '$' && name[1] != '$' &&
                     i > 0 && Text(code, tokens, i - 1) is ":" or "," or "[")
            {
                checks++;
                var walk = ShapeWalker.Walk(code, tokens, token.Start, CompletionCursorRole.FieldReferenceString, catalog.Definition, rootShape, cancellationToken);
                if (walk.ShapeId is { } shape && FieldReferenceShapes.Contains(shape) && !IsPositional(name[1..]))
                    Field(issues, code, tokens, i, name[1..], root, dialect, catalog.Definition, cancellationToken, reference: true);
            }
        }
        Structure(issues, code, tokens, rootShape == "Pipeline");
        return [.. issues.OrderBy(static issue => issue.Position).ThenBy(static issue => issue.Kind, StringComparer.Ordinal)];
    }

    /// <summary>"3:15": 1-based line and column of a UTF-16 offset.</summary>
    internal static string At(string code, int position)
    {
        var line = 1;
        var start = 0;
        for (var i = 0; i < position && i < code.Length; i++)
            if (code[i] == '\n') { line++; start = i + 1; }
        return $"{line}:{position - start + 1}";
    }

    private static void Operator(List<LocalAgentQueryIssue> issues, Catalog catalog, int position, string name, ShapeWalkResult walk)
    {
        if (ExtendedJson.TryGetValue(name, out var constructor))
        {
            issues.Add(new(position, "ExtendedJson", name, constructor));
            return;
        }
        var known = catalog.Operators.TryGetValue(name, out var kinds) ? kinds : SymbolKinds.None;
        var expected = walk.ExpectedKinds & OperatorKinds;
        if (walk.ShapeId == "Stage" && (known & SymbolKinds.AggregationStage) == 0)
        {
            issues.Add(new(position, "UnknownStage", name, Fix(name, catalog.Named(SymbolKinds.AggregationStage))));
            return;
        }
        if (known != SymbolKinds.None) return;
        issues.Add(new(position, "UnknownOperator", name, Fix(name, catalog.Named(expected == SymbolKinds.None ? OperatorKinds : expected))));
    }

    private static void Field(List<LocalAgentQueryIssue> issues, string code, List<MongoToken> tokens, int index, string path,
        PipelineInfo root, EditorDialects dialect, LanguageDefinition definition, CancellationToken cancellationToken, bool reference = false)
    {
        var position = tokens[index].Start;
        var scope = root;
        var open = PipelineStageReader.FindPipelineRoot(tokens, code, position, dialect);
        if (open >= 0)
        {
            if (EnclosingStage(code, tokens, open, index) is { } stage && OtherScopeStages.Contains(stage)) return;
            scope = root.Apply(PipelineStageReader.ReadStagesBefore(tokens, code, open, position, definition, cancellationToken));
        }
        else if (reference) return; // "$campo" outside a pipeline is a literal string, not a reference.
        if (!scope.IsKnown || Exists(scope, path)) return;
        var fix = Fix(path, scope.Fields.Keys);
        issues.Add(new(position, "UnknownField", reference ? "$" + path : path, fix is null ? null : reference ? "$" + fix : fix));
    }

    // A path exists when a known field is it, is under it, or is an ancestor whose children are not known (computed or
    // opaque). A known ancestor with known children, or with a scalar type, makes the path unknown.
    private static bool Exists(PipelineInfo scope, string path)
    {
        var fields = scope.Fields;
        if (fields.ContainsKey(path) || fields.Keys.Any(known => known.StartsWith(path + ".", StringComparison.Ordinal))) return true;
        var segments = path.Split('.');
        for (var length = segments.Length - 1; length > 0; length--)
        {
            var ancestor = string.Join('.', segments.Take(length));
            if (!fields.TryGetValue(ancestor, out var field)) continue;
            if (fields.Keys.Any(known => known.StartsWith(ancestor + ".", StringComparison.Ordinal))) return false;
            // Without known children an object, array or computed value may hold anything: nothing to compare with.
            return field.Types.Count == 0 || field.Types.Any(static type => type is "object" or "document" or "array" or "unknown");
        }
        return false;
    }

    // The fix only when it is clearly the same name mistyped: a small edit distance for its length.
    private static string? Fix(string name, IEnumerable<string> candidates)
    {
        var closest = LocalAgentToolGuidance.Closest(name, candidates);
        if (closest.Count == 0) return null;
        var distance = LocalAgentToolGuidance.Distance(name.ToLowerInvariant(), closest[0].ToLowerInvariant());
        return distance <= Math.Max(2, name.Length / 3) ? closest[0] : null;
    }

    private static bool IsPositional(string path) =>
        path.Split('.').Any(static segment => segment.Length == 0 || segment[0] == '$' || segment.All(char.IsAsciiDigit));

    // Pipeline structure: one stage per object, the stages that must come first or last, $group with _id.
    private static void Structure(List<LocalAgentQueryIssue> issues, string code, List<MongoToken> tokens, bool rootIsPipeline)
    {
        var opens = new List<int>();
        if (rootIsPipeline) opens.Add(0);
        for (var i = 0; i + 2 < tokens.Count; i++)
            if (Text(code, tokens, i) == "aggregate" && Text(code, tokens, i + 1) == "(" && Text(code, tokens, i + 2) == "[") opens.Add(i + 2);
        foreach (var open in opens)
        {
            var stages = Elements(code, tokens, open).ToList();
            for (var s = 0; s < stages.Count; s++)
            {
                var keys = Keys(code, tokens, stages[s]).ToList();
                if (keys.Count == 0) continue;
                var name = Unquote(Text(code, tokens, keys[0]));
                if (keys.Count > 1)
                    issues.Add(new(tokens[keys[1]].Start, "OneKeyPerStage", $"{name} e {Unquote(Text(code, tokens, keys[1]))} no mesmo estágio",
                        "um objeto por estágio"));
                if (LastOnlyStages.Contains(name) && s < stages.Count - 1)
                    issues.Add(new(tokens[keys[0]].Start, "StageOrder", name, "último estágio"));
                if (FirstOnlyStages.Contains(name) && s > 0)
                    issues.Add(new(tokens[keys[0]].Start, "StageOrder", name, "primeiro estágio"));
                if (name == "$group" && Text(code, tokens, keys[0] + 2) == "{" &&
                    !Keys(code, tokens, keys[0] + 2).Any(key => Unquote(Text(code, tokens, key)) == "_id"))
                    issues.Add(new(tokens[keys[0]].Start, "GroupWithoutId", "$group", "_id"));
            }
        }
    }

    // The key whose value is the object that holds the key at index ($sort for { $sort: { total: -1 } }).
    private static string? Owner(string code, List<MongoToken> tokens, int index)
    {
        var depth = 0;
        for (var i = index - 1; i >= 0; i--)
        {
            var text = Text(code, tokens, i);
            if (tokens[i].Kind != MongoTokenKind.Punctuation) continue;
            if (text is "}" or "]" or ")") depth++;
            else if (text is "{" or "[" or "(" && depth-- == 0)
                return text == "{" && i >= 2 && Text(code, tokens, i - 1) == ":" ? Unquote(Text(code, tokens, i - 2)) : null;
        }
        return null;
    }

    // The first key of the top-level stage that holds the token, if the token is inside one.
    private static string? EnclosingStage(string code, List<MongoToken> tokens, int open, int index)
    {
        foreach (var stage in Elements(code, tokens, open))
        {
            var close = MatchingClose(code, tokens, stage);
            if (index <= stage || close >= 0 && index >= close) continue;
            return Keys(code, tokens, stage).Select(key => Unquote(Text(code, tokens, key))).FirstOrDefault();
        }
        return null;
    }

    // Indexes of the '{' tokens that open the elements of the array opened at open.
    private static IEnumerable<int> Elements(string code, List<MongoToken> tokens, int open)
    {
        var close = MatchingClose(code, tokens, open);
        var end = close < 0 ? tokens.Count : close;
        for (var i = open + 1; i < end; i++)
        {
            if (Text(code, tokens, i) is "{" or "[" or "(")
            {
                if (Text(code, tokens, i) == "{") yield return i;
                var inner = MatchingClose(code, tokens, i);
                if (inner < 0) yield break;
                i = inner;
            }
        }
    }

    // Indexes of the key tokens directly inside the object opened at open.
    private static IEnumerable<int> Keys(string code, List<MongoToken> tokens, int open)
    {
        if (Text(code, tokens, open) != "{") yield break;
        var close = MatchingClose(code, tokens, open);
        var end = close < 0 ? tokens.Count : close;
        for (var i = open + 1; i < end; i++)
        {
            var text = Text(code, tokens, i);
            if (text is "{" or "[" or "(")
            {
                var inner = MatchingClose(code, tokens, i);
                if (inner < 0) yield break;
                i = inner;
                continue;
            }
            if (tokens[i].Kind is MongoTokenKind.Identifier or MongoTokenKind.String && i + 1 < end && Text(code, tokens, i + 1) == ":" &&
                (i == open + 1 || Text(code, tokens, i - 1) == ","))
                yield return i;
        }
    }

    private static int MatchingClose(string code, List<MongoToken> tokens, int open)
    {
        var depth = 0;
        for (var i = open; i < tokens.Count; i++)
        {
            var text = Text(code, tokens, i);
            if (tokens[i].Kind != MongoTokenKind.Punctuation) continue;
            if (text is "{" or "[" or "(") depth++;
            else if (text is "}" or "]" or ")" && --depth == 0) return i;
        }
        return -1;
    }

    private static List<MongoToken> Tokens(string code)
    {
        var tokens = new List<MongoToken>();
        MongoLexer.Tokenize(code.AsSpan(), tokens);
        tokens.RemoveAll(static token => token.IsComment);
        return tokens;
    }

    private static string Text(string code, List<MongoToken> tokens, int index) =>
        index >= 0 && index < tokens.Count ? code.Substring(tokens[index].Start, tokens[index].Length) : "";

    private static string Unquote(string value) => value.Length >= 2 && value[0] is '\'' or '"' or '`' && value[^1] == value[0] ? value[1..^1] : value;
}
