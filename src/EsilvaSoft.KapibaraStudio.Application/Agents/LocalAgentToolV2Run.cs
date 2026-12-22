using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using static EsilvaSoft.KapibaraStudio.Application.Agents.AgentProductToolNames;
using static EsilvaSoft.KapibaraStudio.Application.Agents.LocalAgentEditPassage;
using static EsilvaSoft.KapibaraStudio.Application.Agents.LocalAgentResultProjection;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;

/// <summary>
/// One call of a <c>kapibara-tools-v2</c> metadata tool, made of reads of the v1 tools that are its sources. The session
/// enumerates <see cref="Reads"/>, sends each one through the runtime exactly like a v1 call (same gates, quota, audit and
/// release checks) and stores its result in <see cref="Last"/> before asking for the next read. Only v1 tools of the turn
/// plan are read, so a v2 call never reaches more than the plan allows. The answer is built for the byte budget: the
/// least frequent fields go first, then indexes, and lists are cut at whole names with <c>next</c> pointing after them.
/// </summary>
internal sealed class LocalAgentToolV2Run
{
    private static readonly JsonSerializerOptions Compact = new() { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
    private readonly string _tool;
    private readonly string? _argumentsJson;
    private readonly LocalAgentToolV2Scope _scope;
    private JsonObject _arguments = [];
    private IEnumerable<LocalAgentV1Read>? _reads;
    private string? _database;
    private string? _collection;

    private LocalAgentToolV2Run(string tool, string? argumentsJson, LocalAgentToolV2Scope scope)
    {
        _tool = tool;
        _argumentsJson = argumentsJson;
        _scope = scope;
    }

    public static LocalAgentToolV2Run Start(string tool, string? argumentsJson, LocalAgentToolV2Scope scope)
    {
        ArgumentNullException.ThrowIfNull(tool);
        ArgumentNullException.ThrowIfNull(scope);
        if (!LocalAgentToolsV2.Composed.Contains(tool)) throw new ArgumentException("Tool v2 sem composição.", nameof(tool));
        return new(tool, argumentsJson, scope);
    }

    /// <summary>The result of the read just made; the session sets it before asking for the next one.</summary>
    public AgentToolResult? Last { get; set; }

    /// <summary>The v1 reads of this call, one at a time; empty when the arguments are refused.</summary>
    public IEnumerable<LocalAgentV1Read> Reads => _reads ??= Run();

    /// <summary>The answer, once <see cref="Reads"/> is exhausted.</summary>
    public LocalAgentToolV2Outcome? Outcome { get; private set; }

    private bool Done => Outcome is not null;

    private IEnumerable<LocalAgentV1Read> Run()
    {
        if (!ParseArguments()) yield break;
        var steps = _tool switch
        {
            AgentToolCatalogV2.DescribeTarget => DescribeTarget(),
            AgentToolCatalogV2.FindFields => FindFields(),
            AgentToolCatalogV2.ListNames => ListNames(),
            AgentToolCatalogV2.GetIndexesV2 => IndexesOfTarget(),
            AgentToolCatalogV2.SummarizeResults => SummarizeResults(),
            AgentToolCatalogV2.GetResults => GetResults(),
            AgentToolCatalogV2.GetDiagnostics => GetDiagnostics(),
            AgentToolCatalogV2.ValidateQuery => ValidateQuery(),
            AgentToolCatalogV2.ReadFile => ReadFile(),
            ProposeFileEdit => ProposeFileEditV2(),
            CreateWorkspaceFile => CreateWorkspaceFileV2(),
            _ => MongoReference(),
        };
        foreach (var read in steps) yield return read;
        Outcome ??= Fail("ExecutionFailed");
    }

    private bool ParseArguments()
    {
        var schema = AgentToolCatalogV2.Find(_tool)!.InputSchemaJson;
        if (!LocalAgentToolGuidance.Accepts(schema, _argumentsJson ?? "{}") ||
            LocalAgentToolGuidance.ParseObject(_argumentsJson ?? "{}") is not { } arguments)
        {
            Outcome = Fail(AgentToolValidation.InvalidArguments);
            return false;
        }
        _arguments = arguments;
        return true;
    }

    // describe_target: the tab target in one call. Fields need the schema consent (get_cached_schema in the plan).
    private IEnumerable<LocalAgentV1Read> DescribeTarget()
    {
        // Announced only with its source in the plan; checked again so no read ever depends on that.
        if (!Has(GetWorkspaceContext))
        {
            Outcome = Fail(AgentToolValidation.PermissionDenied);
            yield break;
        }
        foreach (var read in ResolveTarget(Text("database"), Text("collection"), needsCollection: false)) yield return read;
        if (Done) yield break;
        yield return Read(GetWorkspaceContext, []);
        if (Interrupted()) yield break;
        if (Succeeded() is not { } workspace)
        {
            Outcome = Fail(Last!.ErrorCode ?? "ExecutionFailed");
            yield break;
        }

        var fields = (IReadOnlyList<LocalAgentSchemaField>?)null;
        var schema = new JsonObject();
        string? fieldsReason;
        var cut = false;
        if (_collection is null) fieldsReason = "NoCollection";
        else if (!Has(GetCachedSchema)) fieldsReason = "SchemaConsentOff";
        else
        {
            yield return Read(GetCachedSchema, Namespace());
            if (Interrupted()) yield break;
            (fields, fieldsReason, cut) = ReadSchema(Succeeded(), Last!.ErrorCode, schema);
        }

        var indexes = new LocalAgentToolV2Indexes();
        if (_collection is not null)
            foreach (var read in ReadIndexes("all", indexes)) yield return read;
        if (Done) yield break;

        var activeFile = workspace["activeFile"] is JsonObject file && file["name"] is JsonValue fileName &&
            fileName.TryGetValue<string>(out var name)
            ? new JsonObject { ["name"] = name, ["editable"] = _scope.CanEditBuffer }
            : null;
        var indexReason = _collection is null ? "NoCollection" : indexes.Reason;
        JsonObject Build(int fieldCount, int indexCount)
        {
            var data = new JsonObject { ["target"] = Target() };
            foreach (var (key, value) in schema) data[key] = value?.DeepClone();
            data["fields"] = fields is null ? null : Strings(fields.Take(fieldCount).Select(static field => field.Compact));
            if (fields is null) data["fieldsReason"] = fieldsReason;
            else if (fieldCount < fields.Count) data["fieldsOmitted"] = fields.Count - fieldCount;
            data["indexes"] = indexReason is not null ? null : Strings(indexes.Items.Take(indexCount));
            if (indexReason is not null) data["indexesReason"] = indexReason;
            else if (indexCount < indexes.Items.Count) data["indexesOmitted"] = indexes.Items.Count - indexCount;
            data["activeFile"] = activeFile?.DeepClone();
            return data;
        }

        var (fieldsKept, indexesKept) = FitTwo(Build, fields?.Count ?? 0, indexes.Items.Count);
        Outcome = new(Build(fieldsKept, indexesKept), cut || indexes.Cut || fieldsKept < (fields?.Count ?? 0) || indexesKept < indexes.Items.Count);
    }

    // find_fields: fields of the cached schema whose path contains the query, without accents or case.
    private IEnumerable<LocalAgentV1Read> FindFields()
    {
        if (!Has(GetCachedSchema))
        {
            Outcome = Fail(AgentToolValidation.PermissionDenied);
            yield break;
        }
        foreach (var read in ResolveTarget(null, Text("collection"), needsCollection: true)) yield return read;
        if (Done) yield break;
        yield return Read(GetCachedSchema, Namespace());
        if (Interrupted()) yield break;
        if (Succeeded() is null)
        {
            Outcome = Fail(Last!.ErrorCode ?? "ExecutionFailed");
            yield break;
        }
        var (fields, reason, cut) = ReadSchema(Succeeded(), null, []);
        if (fields is null)
        {
            Outcome = new(new JsonObject { ["target"] = Target(), ["fields"] = null, ["fieldsReason"] = reason });
            yield break;
        }

        var query = Fold(Text("query")!);
        var matches = fields
            .Select(field => (Field: field, Rank: MatchRank(field.Path, query)))
            .Where(static match => match.Rank < 3)
            .OrderBy(static match => match.Rank).ThenByDescending(static match => match.Field.Occurrence)
            .ThenBy(static match => match.Field.Path, StringComparer.Ordinal)
            .Select(static match => match.Field).ToList();
        if (matches.Count == 0)
        {
            var candidates = fields
                .OrderBy(field => SegmentDistance(field.Path, query)).ThenByDescending(static field => field.Occurrence)
                .ThenBy(static field => field.Path, StringComparer.Ordinal)
                .Take(LocalAgentToolGuidance.MaximumCandidates).Select(static field => field.Path).ToList();
            Outcome = Fail(LocalAgentToolsV2.UnknownField, candidates: candidates);
            yield break;
        }
        var limit = Integer("limit") ?? 10;
        var shown = Math.Min(limit, matches.Count);
        JsonObject Build(int count, int _) => new()
        {
            ["target"] = Target(),
            ["fields"] = Strings(matches.Take(count).Select(static field => field.Compact)),
            ["matches"] = matches.Count,
        };
        var (kept, _) = FitTwo(Build, shown, 0);
        Outcome = new(Build(kept, 0), cut || kept < shown);
    }

    // list_names: collections (default) or databases of the tab's connection, a page of the v1 list at a time.
    private IEnumerable<LocalAgentV1Read> ListNames()
    {
        if (_scope.ConnectionId is null)
        {
            Outcome = Fail(LocalAgentToolsV2.NoTarget);
            yield break;
        }
        var databases = Text("kind") == "databases";
        var skip = Integer("skip") ?? 0;
        var database = databases ? null : Text("database") ?? _scope.Database;
        if (!databases && database is null)
        {
            Outcome = Fail(LocalAgentToolsV2.NoTarget);
            yield break;
        }
        var source = databases ? ListDatabases : ListCollections;
        if (!Has(source))
        {
            Outcome = Fail(AgentToolValidation.PermissionDenied);
            yield break;
        }
        var arguments = new JsonObject { ["connectionId"] = Connection() };
        if (database is not null) arguments["database"] = database;
        arguments["skip"] = skip;
        yield return Read(source, arguments);
        if (Interrupted()) yield break;
        if (Names(Succeeded()) is not { } page)
        {
            Outcome = Fail(Last!.ErrorCode ?? "ExecutionFailed");
            yield break;
        }
        // An empty database named by the model may be a typo: the authorized databases give the candidates.
        if (!databases && page.Items.Count == 0 && skip == 0 && Text("database") is { } named && named != _scope.Database &&
            Has(ListDatabases))
        {
            yield return Read(ListDatabases, new JsonObject { ["connectionId"] = Connection() });
            if (Interrupted()) yield break;
            if (Names(Succeeded()) is { Truncated: false } known && !known.Items.Contains(named, StringComparer.Ordinal))
            {
                Outcome = Fail(LocalAgentToolsV2.UnknownDatabase, candidates: LocalAgentToolGuidance.Closest(named, known.Items));
                yield break;
            }
        }

        var prefix = Text("prefix");
        var matching = page.Items.Select(static (item, index) => (Name: item, Index: index))
            .Where(item => prefix is null || item.Name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)).ToList();
        JsonObject Build(int count, int _)
        {
            var data = new JsonObject { ["kind"] = databases ? "databases" : "collections" };
            if (database is not null) data["database"] = database;
            data["names"] = Strings(matching.Take(count).Select(static item => item.Name));
            return data;
        }
        var (kept, _) = FitTwo(Build, matching.Count, 0);
        // The next page starts right after the last v1 name this message accounts for.
        int? nextSkip = kept < matching.Count ? skip + matching[kept].Index : page.Truncated ? skip + page.Items.Count : null;
        JsonObject? next = null;
        if (nextSkip is { } offset && offset <= 10_000 && offset > skip)
        {
            next = new JsonObject();
            foreach (var key in new[] { "kind", "database", "prefix" })
                if (_arguments[key] is JsonValue value) next[key] = value.DeepClone();
            next["skip"] = offset;
        }
        Outcome = new(Build(kept, 0), kept < matching.Count, next);
    }

    // get_indexes (v2): regular and Atlas Search indexes of the tab collection (or the one named), in the compact format.
    private IEnumerable<LocalAgentV1Read> IndexesOfTarget()
    {
        foreach (var read in ResolveTarget(null, Text("collection"), needsCollection: true)) yield return read;
        if (Done) yield break;
        var indexes = new LocalAgentToolV2Indexes();
        foreach (var read in ReadIndexes(Text("kind") ?? "all", indexes)) yield return read;
        if (Done) yield break;
        if (indexes.Reason is { } reason)
        {
            Outcome = Fail(reason == "ToolDisabled" ? AgentToolValidation.PermissionDenied : reason);
            yield break;
        }
        JsonObject Build(int count, int _) => new() { ["target"] = Target(), ["indexes"] = Strings(indexes.Items.Take(count)) };
        var (kept, _) = FitTwo(Build, indexes.Items.Count, 0);
        var data = Build(kept, 0);
        if (kept < indexes.Items.Count) data["indexesOmitted"] = indexes.Items.Count - kept;
        Outcome = new(data, indexes.Cut || kept < indexes.Items.Count);
    }

    /// <summary>
    /// Database and collection of the call: the names given, else the tab's. A name the model gives outside the tab is checked
    /// against the authorized names when the plan can list them, so a typo comes back with the closest ones.
    /// </summary>
    private IEnumerable<LocalAgentV1Read> ResolveTarget(string? database, string? collection, bool needsCollection)
    {
        if (_scope.ConnectionId is null)
        {
            Outcome = Fail(LocalAgentToolsV2.NoTarget);
            yield break;
        }
        _database = database ?? _scope.Database;
        _collection = collection ?? (database is null || database == _scope.Database ? _scope.Collection : null);
        if (_database is null || needsCollection && _collection is null)
        {
            Outcome = Fail(LocalAgentToolsV2.NoTarget);
            yield break;
        }
        if (database is not null && database != _scope.Database && Has(ListDatabases))
        {
            yield return Read(ListDatabases, new JsonObject { ["connectionId"] = Connection() });
            if (Interrupted()) yield break;
            if (Names(Succeeded()) is { Truncated: false } known && !known.Items.Contains(database, StringComparer.Ordinal))
            {
                Outcome = Fail(LocalAgentToolsV2.UnknownDatabase, candidates: LocalAgentToolGuidance.Closest(database, known.Items));
                yield break;
            }
        }
        if (collection is not null && (collection != _scope.Collection || _database != _scope.Database) && Has(ListCollections))
        {
            yield return Read(ListCollections, new JsonObject { ["connectionId"] = Connection(), ["database"] = _database });
            if (Interrupted()) yield break;
            if (Names(Succeeded()) is { Truncated: false } known && !known.Items.Contains(collection, StringComparer.Ordinal))
                Outcome = Fail(LocalAgentToolsV2.UnknownCollection, candidates: LocalAgentToolGuidance.Closest(collection, known.Items));
        }
    }

    // Regular and search indexes the plan allows. A kind the plan does not allow is reported, never read some other way.
    private IEnumerable<LocalAgentV1Read> ReadIndexes(string kind, LocalAgentToolV2Indexes indexes)
    {
        var regular = kind is "regular" or "all" && Has(GetIndexes);
        var search = kind is "search" or "all" && Has(GetSearchIndexes);
        if (!regular && !search)
        {
            indexes.Reason = "ToolDisabled";
            yield break;
        }
        string? failure = null;
        var read = 0;
        foreach (var source in new[] { regular ? GetIndexes : null, search ? GetSearchIndexes : null })
        {
            if (source is null) continue;
            yield return Read(source, Namespace());
            if (Interrupted()) yield break;
            if (Succeeded() is not { } page || page["indexes"] is not JsonArray items)
            {
                failure ??= Last!.ErrorCode ?? "ExecutionFailed";
                continue;
            }
            read++;
            indexes.Cut |= page["truncated"] is JsonValue truncated && truncated.GetValueKind() == JsonValueKind.True;
            foreach (var item in items.OfType<JsonObject>())
                if ((source == GetIndexes ? RegularIndex(item) : SearchIndex(item)) is { } text) indexes.Items.Add(text);
        }
        // A deployment without Atlas Search refuses that read; the regular indexes still answer.
        if (read == 0) indexes.Reason = failure;
    }

    /// <summary><c>nome:{chave:1,chave2:-1} unique sparse ttl=3600 partial(campo1,campo2)</c>; filter values never appear.</summary>
    internal static string? RegularIndex(JsonObject index)
    {
        if (StringOf(index["name"]) is not { } name || index["keyFields"] is not JsonArray keys) return null;
        var directions = index["keyDirections"] as JsonArray;
        var text = new StringBuilder(name).Append(":{");
        for (var i = 0; i < keys.Count; i++)
        {
            if (i > 0) text.Append(',');
            text.Append(StringOf(keys[i])).Append(':').Append(directions is not null && i < directions.Count ? StringOf(directions[i]) ?? "1" : "1");
        }
        text.Append('}');
        if (IsTrue(index["unique"])) text.Append(" unique");
        if (IsTrue(index["sparse"])) text.Append(" sparse");
        if (IsTrue(index["hidden"])) text.Append(" hidden");
        if (index["ttlSeconds"] is JsonValue ttl && ttl.TryGetValue<long>(out var seconds))
            text.Append(" ttl=").Append(seconds.ToString(CultureInfo.InvariantCulture));
        if (index["partialFilterFields"] is JsonArray { Count: > 0 } partial)
            text.Append(" partial(").AppendJoin(',', partial.Select(StringOf)).Append(')');
        return text.ToString();
    }

    /// <summary><c>search nome:READY queryable [caminho1,caminho2]</c>; the type (search, vectorSearch) comes first.</summary>
    internal static string? SearchIndex(JsonObject index)
    {
        if (StringOf(index["name"]) is not { } name) return null;
        var text = new StringBuilder(StringOf(index["type"]) ?? "search").Append(' ').Append(name);
        if (StringOf(index["status"]) is { } status) text.Append(':').Append(status);
        if (IsTrue(index["queryable"])) text.Append(" queryable");
        if (index["fieldPaths"] is JsonArray { Count: > 0 } paths) text.Append(" [").AppendJoin(',', paths.Select(StringOf)).Append(']');
        return text.ToString();
    }

    /// <summary>
    /// The cached schema in the compact format of <c>editor-context-v2</c>: <c>caminho:tipo</c>, <c>[]</c> after an array,
    /// the observed types joined by <c>|</c> (main first) and <c>?</c> below 100% occurrence; most frequent first.
    /// </summary>
    private static (IReadOnlyList<LocalAgentSchemaField>? Fields, string? Reason, bool Cut) ReadSchema(JsonObject? cached, string? errorCode, JsonObject header)
    {
        if (cached is null) return (null, errorCode ?? "ExecutionFailed", false);
        if (!IsTrue(cached["available"]) || cached["fields"] is not JsonArray items)
        {
            header["schema"] = "none";
            return (null, StringOf(cached["reason"]) ?? "NoCachedSchema", false);
        }
        header["schema"] = StringOf(cached["source"]) ?? "sampled";
        header["stale"] = StringOf(cached["freshness"]) == "stale";
        if (cached["sampleSize"] is JsonValue sample && sample.TryGetValue<int>(out var size)) header["sample"] = size;
        var raw = items.OfType<JsonObject>()
            .Select(static item => (Path: StringOf(item["path"]), Primary: StringOf(item["primaryType"]), Item: item))
            .Where(static item => item.Path is not null && item.Primary is not null)
            .Select(static item => new LocalAgentObservedField(item.Path!, item.Primary!,
                item.Item["types"] is JsonArray observed
                    ? [.. observed.OfType<JsonObject>().Select(static type => (StringOf(type["type"]),
                        type["count"] is JsonValue count && count.TryGetValue<long>(out var n) ? n : 0)).Where(static type => type.Item1 is not null)
                        .Select(static type => (type.Item1!, type.Item2))]
                    : [],
                item.Item["occurrence"] is JsonValue value && value.TryGetValue<double>(out var share) ? share : 1));
        return (CompactFields(raw), null, IsTrue(cached["truncated"]));
    }

    /// <summary>
    /// Fields in the compact format of <c>editor-context-v2</c>: <c>caminho:tipo</c>, <c>[]</c> after an array, the observed
    /// types joined by <c>|</c> (main first) and <c>?</c> below 100% occurrence; most frequent first, then by path.
    /// </summary>
    internal static List<LocalAgentSchemaField> CompactFields(IEnumerable<LocalAgentObservedField> observed)
    {
        var raw = observed.ToList();
        var arrays = raw.Where(static item => AutocompleteTargetField.ContractType(item.Primary) == "array")
            .Select(static item => item.Path).ToHashSet(StringComparer.Ordinal);
        var fields = new List<LocalAgentSchemaField>(raw.Count);
        foreach (var item in raw)
        {
            var types = new List<string> { AutocompleteTargetField.ContractType(item.Primary) };
            foreach (var type in item.Types.OrderByDescending(static type => type.Count).Select(static type => AutocompleteTargetField.ContractType(type.Type)))
                if (!types.Contains(type)) types.Add(type);
            fields.Add(new(item.Path, ArrayPath(item.Path, arrays) + ":" + string.Join('|', types) + (item.Occurrence < 1 ? "?" : ""), item.Occurrence));
        }
        return [.. fields.OrderByDescending(static field => field.Occurrence).ThenBy(static field => field.Path, StringComparer.Ordinal)];
    }

    // "itens.sku" under the array "itens" reads "itens[].sku".
    private static string ArrayPath(string path, HashSet<string> arrays)
    {
        var segments = path.Split('.');
        var text = new StringBuilder();
        for (var i = 0; i < segments.Length; i++)
        {
            if (i > 0) text.Append('.');
            text.Append(segments[i]);
            if (i < segments.Length - 1 && arrays.Contains(string.Join('.', segments, 0, i + 1))) text.Append("[]");
        }
        return text.ToString();
    }

    // 0: a segment equals the query; 1: a segment starts with it; 2: the path contains it; 3: no match.
    private static int MatchRank(string path, string query)
    {
        var segments = path.Split('.').Select(Fold).ToArray();
        if (segments.Any(segment => segment == query)) return 0;
        if (segments.Any(segment => segment.StartsWith(query, StringComparison.Ordinal))) return 1;
        return Fold(path).Contains(query, StringComparison.Ordinal) ? 2 : 3;
    }

    private static int SegmentDistance(string path, string query) =>
        path.Split('.').Min(segment => LocalAgentToolGuidance.Distance(Fold(segment), query));

    /// <summary>Lower case without diacritics: "Endereço" and "endereco" are the same query.</summary>
    internal static string Fold(string text)
    {
        var decomposed = text.Normalize(NormalizationForm.FormD);
        var folded = new StringBuilder(decomposed.Length);
        foreach (var c in decomposed)
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) folded.Append(char.ToLowerInvariant(c));
        return folded.ToString().Normalize(NormalizationForm.FormC);
    }

    /// <summary>
    /// The most items of two lists that fit the budget: the first list shrinks before the second, whole items only. Both
    /// lists keep their order, so what goes first is what matters least.
    /// </summary>
    private (int First, int Second) FitTwo(Func<int, int, JsonObject> build, int first, int second)
    {
        var budget = Math.Max(0, _scope.MaximumBytes - LocalAgentToolsV2.EnvelopeBytes);
        bool Fits(int a, int b) => Encoding.UTF8.GetByteCount(build(a, b).ToJsonString(Compact)) <= budget;
        if (Fits(first, second)) return (first, second);
        if (Fits(0, second)) return (Largest(first, count => Fits(count, second)), second);
        return (0, Largest(second, count => Fits(0, count)));
    }

    private static int Largest(int maximum, Func<int, bool> fits)
    {
        int low = 0, high = maximum;
        while (low < high)
        {
            var middle = (low + high + 1) / 2;
            if (fits(middle)) low = middle; else high = middle - 1;
        }
        return low;
    }

    private static LocalAgentV1Read Read(string tool, JsonObject arguments) => new(tool, arguments.ToJsonString());

    private JsonObject Namespace() => new() { ["connectionId"] = Connection(), ["database"] = _database, ["collection"] = _collection };

    private string Connection() => _scope.ConnectionId!.Value.ToString("D");

    private string Target() => _collection is null ? _database! : _database + "." + _collection;

    private bool Has(string tool) => _scope.PlanTools.Contains(tool);

    // A cancelled read ends the call; a spent turn budget ends it too, with that code, instead of reading half a target.
    private bool Interrupted()
    {
        if (Last is null || Last.Status == AgentToolResultStatus.Cancelled) Outcome = Fail(LocalAgentToolsV2.CancelledCode);
        else if (Last.ErrorCode is "ToolCallLimitExceeded" or "DeadlineExceeded" or "Busy") Outcome = Fail(Last.ErrorCode);
        return Done;
    }

    private JsonObject? Succeeded() =>
        Last is { Status: AgentToolResultStatus.Succeeded } result ? LocalAgentToolGuidance.ParseObject(result.Data) : null;

    private static LocalAgentNamePage? Names(JsonObject? page) =>
        page?["names"] is JsonArray names
            ? new([.. names.Select(StringOf).OfType<string>()], IsTrue(page["truncated"]))
            : null;

    private string? Text(string key) => StringOf(_arguments[key]);

    private int? Integer(string key) => _arguments[key] is JsonValue value && value.TryGetValue<int>(out var number) ? number : null;

    private static LocalAgentToolV2Outcome Fail(string code, string? hint = null, IReadOnlyList<string>? candidates = null) =>
        new(null, ErrorCode: code, Hint: hint, Candidates: candidates);

    private static JsonArray Strings(IEnumerable<string> items) => new([.. items.Select(static item => (JsonNode?)item)]);

    private static string? StringOf(JsonNode? node) => node is JsonValue value && value.TryGetValue<string>(out var text) ? text : null;

    private static bool IsTrue(JsonNode? node) => node is JsonValue value && value.GetValueKind() == JsonValueKind.True;

    // The package 3 tools: get_results, summarize_results and get_diagnostics, composed over reads of
    // get_query_results and get_query_diagnostics of the plan. They read only the human execution captured in the tab, never
    // MongoDB, and build their answer for the budget: whole documents, the most frequent fields, the last log lines.

    /// <summary>Most get_query_results pages (100 documents each) one summary reads; past them the summary is marked cut.</summary>
    internal const int SummaryPages = 5;

    private const int PageLimit = 100;
    private const int MaximumSkip = 100_000;
    private const int MaximumErrorChars = 500;
    private const string ResultIndexHint = "resultIndex não existe na execução capturada. Chame com {} para o primeiro conjunto de resultados.";

    // get_results: documents of the capture, projected to fields in memory before the budget is measured.
    private IEnumerable<LocalAgentV1Read> GetResults()
    {
        if (!Has(GetQueryResults))
        {
            Outcome = Fail(AgentToolValidation.PermissionDenied);
            yield break;
        }
        var resultIndex = Integer("resultIndex") ?? 0;
        var skip = Integer("skip") ?? 0;
        var limit = Integer("limit");
        List<string>? fields = _arguments["fields"] is JsonArray asked ? [.. asked.Select(StringOf).OfType<string>().Distinct(StringComparer.Ordinal)] : null;
        yield return Read(GetQueryResults, new JsonObject { ["resultIndex"] = resultIndex, ["skip"] = skip, ["limit"] = limit ?? PageLimit });
        if (Interrupted()) yield break;
        if (ResultsPage() is not { } page) yield break;

        var documents = page.Documents;
        if (fields is not null)
        {
            // A path no document of the whole set has is a typo, not a sparse field: say so with the closest paths.
            var known = documents.OfType<JsonObject>().SelectMany(static document => PathsOf(document, "")).ToHashSet(StringComparer.Ordinal);
            if (known.Count > 0 && skip == 0 && !page.HasMore && fields.FirstOrDefault(field => !known.Contains(field)) is { } missing)
            {
                Outcome = Fail(LocalAgentToolsV2.UnknownField, candidates: LocalAgentToolGuidance.Closest(missing, known));
                yield break;
            }
            documents = [.. documents.Select(document => document is JsonObject source ? Project(source, fields) : document)];
        }

        JsonObject Build(int count)
        {
            var data = new JsonObject();
            if (page.Sets > 1) data["sets"] = page.Sets;
            data["results"] = new JsonArray([.. documents.Take(count).Select(static document => document?.DeepClone())]);
            if (page.SourceCut) data["sourceCut"] = true;
            return data;
        }
        JsonObject? NextAfter(int count)
        {
            var offset = skip + count;
            if (count == documents.Count && !page.HasMore || offset > MaximumSkip || count == 0) return null;
            var next = new JsonObject { ["resultIndex"] = resultIndex, ["skip"] = offset };
            if (limit is { } asked) next["limit"] = asked;
            if (fields is not null) next["fields"] = Strings(fields);
            return next;
        }
        var kept = Largest(documents.Count, count => LocalAgentToolResponseV2.MessageBytes(Build(count), true, NextAfter(count)) <= _scope.MaximumBytes);
        if (kept == 0 && documents.Count > 0)
        {
            Outcome = Fail(AgentToolValidation.ResultTooLarge);
            yield break;
        }
        Outcome = new(Build(kept), kept < documents.Count || page.Truncated, NextAfter(kept));
    }

    // summarize_results: paths, types and frequencies of the captured documents, never their values.
    private IEnumerable<LocalAgentV1Read> SummarizeResults()
    {
        if (!Has(GetQueryResults))
        {
            Outcome = Fail(AgentToolValidation.PermissionDenied);
            yield break;
        }
        var resultIndex = Integer("resultIndex") ?? 0;
        var documents = new List<string>();
        LocalAgentResultsPage? page = null;
        var pages = 0;
        do
        {
            yield return Read(GetQueryResults, new JsonObject { ["resultIndex"] = resultIndex, ["skip"] = documents.Count, ["limit"] = PageLimit });
            if (Interrupted()) yield break;
            page = ResultsPage();
            if (page is null) yield break;
            pages++;
            documents.AddRange(page.Raw);
        }
        while (page.HasMore && page.Raw.Count > 0 && pages < SummaryPages && documents.Count < MaximumSkip);

        var schema = new SchemaBuilder().AddDocumentsAsSample(documents).Build();
        var fields = CompactFields(schema.Descendants().Select(static node => new LocalAgentObservedField(node.Path, node.PrimaryType,
            [.. node.Types.Select(static type => (type.Key, (long)type.Value))], node.Occurrence ?? 1)));
        JsonObject Build(int count)
        {
            var data = new JsonObject { ["docs"] = documents.Count };
            if (page.Sets > 1) data["sets"] = page.Sets;
            if (page.SourceCut) data["sourceCut"] = true;
            data["fields"] = Strings(fields.Take(count).Select(static field => field.Compact + " " + Percent(field.Occurrence)));
            if (count < fields.Count) data["fieldsOmitted"] = fields.Count - count;
            return data;
        }
        var kept = Largest(fields.Count, count => LocalAgentToolResponseV2.MessageBytes(Build(count), true, null) <= _scope.MaximumBytes);
        // Unread pages make the count and the frequencies partial: cut says so.
        Outcome = new(Build(kept), kept < fields.Count || page.HasMore || schema.IsTruncated);
    }

    // get_diagnostics: status, error code, the first line of the error and the last log lines that fit.
    private IEnumerable<LocalAgentV1Read> GetDiagnostics()
    {
        if (!Has(GetQueryDiagnostics))
        {
            Outcome = Fail(AgentToolValidation.PermissionDenied);
            yield break;
        }
        yield return Read(GetQueryDiagnostics, []);
        if (Interrupted()) yield break;
        if (Succeeded() is not { } diagnostics)
        {
            Outcome = Fail(Last!.ErrorCode ?? "ExecutionFailed");
            yield break;
        }
        if (!IsTrue(diagnostics["available"]))
        {
            Outcome = Fail(LocalAgentToolsV2.NoCapturedExecution);
            yield break;
        }
        var error = (StringOf(diagnostics["errors"]) ?? "").Split('\n').Select(static line => line.TrimEnd('\r').Trim())
            .FirstOrDefault(static line => line.Length > 0);
        if (error is { Length: > MaximumErrorChars }) error = error[..MaximumErrorChars] + "…";
        var lines = (StringOf(diagnostics["messages"]) ?? "").Split('\n').Select(static line => line.TrimEnd('\r'))
            .Where(static line => line.Trim().Length > 0).ToList();
        var sourceCut = IsTrue(diagnostics["truncated"]);
        JsonObject Build(IReadOnlyList<string> tail)
        {
            var data = new JsonObject
            {
                ["status"] = StringOf(diagnostics["status"]),
                ["code"] = StringOf(diagnostics["errorCode"]),
                ["error"] = error,
                ["tail"] = Strings(tail),
            };
            if (tail.Count < lines.Count) data["tailOmitted"] = lines.Count - tail.Count;
            if (sourceCut) data["sourceCut"] = true;
            return data;
        }
        bool Fits(IReadOnlyList<string> tail) => LocalAgentToolResponseV2.MessageBytes(Build(tail), true, null) <= _scope.MaximumBytes;
        var kept = Largest(lines.Count, count => Fits(lines[^count..]));
        if (kept > 0 || lines.Count == 0)
        {
            Outcome = new(Build(lines[^kept..]), kept < lines.Count);
            yield break;
        }
        // Not even the last line fits whole: its end, where the error usually is, goes with a mark.
        var last = lines[^1];
        var chars = Largest(last.Length, count => Fits(["…" + last[^count..]]));
        Outcome = new(Build(chars == 0 ? [] : ["…" + last[^chars..]]), true);
    }

    // One get_query_results page, or the outcome that ends the call: no capture, a result index past the sets, a refusal.
    private LocalAgentResultsPage? ResultsPage()
    {
        if (Succeeded() is not { } page)
        {
            var code = Last!.ErrorCode ?? "ExecutionFailed";
            Outcome = Fail(code, code == AgentToolValidation.InvalidArguments ? ResultIndexHint : null);
            return null;
        }
        if (!IsTrue(page["available"]))
        {
            Outcome = Fail(LocalAgentToolsV2.NoCapturedExecution);
            return null;
        }
        List<string> raw = page["results"] is JsonArray items ? [.. items.Select(StringOf).OfType<string>()] : [];
        var sets = page["resultSetCount"] is JsonValue count && count.TryGetValue<int>(out var number) ? number : 1;
        return new([.. raw.Select(ParseDocument)], raw, sets, IsTrue(page["hasMore"]), IsTrue(page["truncated"]), IsTrue(page["sourceTruncated"]));
    }

    // A captured value is usually a document; a console expression may give any JSON, and text that is not JSON stays text.
    private static JsonNode? ParseDocument(string ejson)
    {
        try { return JsonNode.Parse(ejson, documentOptions: new JsonDocumentOptions { MaxDepth = 128 }); }
        catch (JsonException) { return JsonValue.Create(ejson); }
    }

    // "100%" only when every document has the field; a rare field still shows at least 1%.
    private static string Percent(double occurrence) =>
        (occurrence >= 1 ? 100 : Math.Clamp((int)Math.Floor(occurrence * 100), 1, 99)).ToString(CultureInfo.InvariantCulture) + "%";

    // Package 4 of kapibara-tools-v2: validate_query checks code locally (LocalAgentQueryValidator),
    // reading only the cached schema of its target through get_cached_schema when the plan has it, and
    // mongo_reference answers from the language catalog (LocalAgentMongoReference) without any read.

    private IEnumerable<LocalAgentV1Read> ValidateQuery()
    {
        // Announced only with a source in the plan; checked again so the call never depends on that.
        if (!Has(GetWorkspaceContext) && !Has(GetCachedSchema))
        {
            Outcome = Fail(AgentToolValidation.PermissionDenied);
            yield break;
        }
        var code = Text("code")!;
        foreach (var read in CheckCode(code, Text("collection"))) yield return read;
        if (Done) yield break;
        var issues = _issues!;
        JsonObject Build(int count)
        {
            var data = new JsonObject { ["valid"] = issues.Count == 0 };
            if (_checkedSchema) data["target"] = Target();
            else data["fieldsReason"] = _fieldsReason;
            data["issues"] = Issues(code, issues, count);
            if (count < issues.Count) data["issuesOmitted"] = issues.Count - count;
            return data;
        }
        var kept = Largest(issues.Count, count => LocalAgentToolResponseV2.MessageBytes(Build(count), count < issues.Count, null) <= _scope.MaximumBytes);
        Outcome = new(Build(kept), Cut: kept < issues.Count);
    }

    private IReadOnlyList<LocalAgentQueryIssue>? _issues;
    private bool _checkedSchema;
    private string? _fieldsReason;

    // The check of validate_query, shared with propose_file_edit: the target from the argument, the code or the tab, its
    // cached schema when the plan has it, then the local validator. Sets _issues, _checkedSchema and _fieldsReason.
    private IEnumerable<LocalAgentV1Read> CheckCode(string code, string? argument)
    {
        var (codeDatabase, codeCollection) = LocalAgentQueryValidator.Target(code, _scope.Database);
        _collection = argument ?? codeCollection ?? _scope.Collection;
        _database = (argument is null ? codeDatabase : null) ?? _scope.Database;

        CollectionSchema? schema = null;
        if (_scope.ConnectionId is null || _database is null || _collection is null) _fieldsReason = "NoCollection";
        else if (!Has(GetCachedSchema)) _fieldsReason = "SchemaConsentOff";
        else
        {
            yield return Read(GetCachedSchema, Namespace());
            if (Interrupted()) yield break;
            var cached = Succeeded();
            schema = SchemaOf(cached);
            _fieldsReason = schema is null ? ReadSchema(cached, Last!.ErrorCode, []).Reason ?? "NoSchema" : null;
        }
        _checkedSchema = schema is not null;
        _issues = LocalAgentQueryValidator.Validate(code, schema);
    }

    private static JsonArray Issues(string code, IReadOnlyList<LocalAgentQueryIssue> issues, int count) =>
        new([.. issues.Take(count).Select(issue => (JsonNode?)Issue(code, issue))]);

    private IEnumerable<LocalAgentV1Read> MongoReference()
    {
        var name = Text("name");
        var query = Text("query");
        if (name is null && query is null)
        {
            Outcome = Fail(AgentToolValidation.InvalidArguments, "Informe name (ex.: $lookup) ou query (ex.: agrupar por mês).");
            yield break;
        }
        if (name is not null)
        {
            Outcome = LocalAgentMongoReference.Lookup(name) is { } entry
                ? Fits(entry)
                : Fail(LocalAgentToolsV2.UnknownName, candidates: LocalAgentMongoReference.Closest(name));
            yield break;
        }
        var matches = LocalAgentMongoReference.Search(query!);
        Outcome = Fits(new JsonObject { ["matches"] = Strings(matches) });
    }

    // The reference is a few hundred bytes; a budget too small for it is an error, never a silent cut.
    private LocalAgentToolV2Outcome Fits(JsonObject data) =>
        LocalAgentToolResponseV2.MessageBytes(data, false, null) <= _scope.MaximumBytes ? new(data) : Fail(AgentToolValidation.ResultTooLarge);

    private static JsonObject Issue(string code, LocalAgentQueryIssue issue)
    {
        var item = new JsonObject
        {
            ["at"] = LocalAgentQueryValidator.At(code, issue.Position),
            ["kind"] = issue.Kind,
            ["msg"] = issue.Message,
        };
        if (issue.Fix is not null) item["fix"] = issue.Fix;
        return item;
    }

    // The cached schema (get_cached_schema's fields) as the autocomplete schema the validator walks.
    private static CollectionSchema? SchemaOf(JsonObject? cached)
    {
        if (cached is null || !IsTrue(cached["available"]) || cached["fields"] is not JsonArray fields) return null;
        var builder = new SchemaBuilder();
        foreach (var field in fields.OfType<JsonObject>())
        {
            if (StringOf(field["path"]) is not { Length: > 0 } path) continue;
            var types = (field["types"] as JsonArray)?.OfType<JsonObject>()
                .Select(static type => (Type: StringOf(type["type"]), Count: type["count"] is JsonValue count && count.TryGetValue<long>(out var n) ? n : 1))
                .Where(static type => type.Type is not null)
                .ToDictionary(static type => type.Type!, static type => type.Count, StringComparer.Ordinal) ?? [];
            if (types.Count == 0 && StringOf(field["primaryType"]) is { } primary) types[primary] = 1;
            builder.AddLearnedField(path.Split('.'), types, isArray: types.ContainsKey("array"));
        }
        return builder.Build();
    }

    // Package 5 of kapibara-tools-v2, the workspace files. read_file is one read_workspace_file read (the
    // runtime read planned next to a workspace-file proposal); propose_file_edit is the v1 proposal with the attached
    // tab as the default target, the issues of validate_query on the proposed code and, when old_text does not
    // apply, the closest passage of the text the model may read; create_workspace_file is the v1 call. None writes
    // anything the v1 tools would not: every proposal and file still goes through the runtime and the user's review.

    private const int MaximumReadLines = 2000;

    private IEnumerable<LocalAgentV1Read> ReadFile()
    {
        if (!Has(ReadWorkspaceFile))
        {
            Outcome = Fail(AgentToolValidation.PermissionDenied);
            yield break;
        }
        var path = Text("path")!;
        var start = Integer("startLine") ?? 1;
        var wanted = Integer("lines") ?? MaximumReadLines;
        yield return Read(ReadWorkspaceFile, new JsonObject { ["path"] = path, ["startLine"] = start, ["lines"] = wanted });
        if (Interrupted()) yield break;
        if (Succeeded() is not { } window)
        {
            Outcome = Fail(Last!.ErrorCode ?? "ExecutionFailed");
            yield break;
        }
        var lines = TextsOf(window["lines"]);
        var total = window["totalLines"] is JsonValue value && value.TryGetValue<int>(out var count) ? count : lines.Count;
        var shown = StringOf(window["path"]) ?? path;

        // Lines are sent as they are, without numbers, so old_text can be copied from them; startLine numbers the first.
        JsonObject Build(int kept) => new()
        {
            ["path"] = shown,
            ["startLine"] = start,
            ["totalLines"] = total,
            ["lines"] = Strings(lines.Take(kept)),
        };
        JsonObject? NextFor(int kept) => start - 1 + kept < total ? new JsonObject { ["path"] = path, ["startLine"] = start + kept } : null;
        var fitting = Largest(lines.Count, kept =>
            LocalAgentToolResponseV2.MessageBytes(Build(kept), kept < lines.Count, NextFor(kept)) <= _scope.MaximumBytes);
        if (fitting == 0 && lines.Count > 0)
        {
            Outcome = Fail(AgentToolValidation.ResultTooLarge);
            yield break;
        }
        Outcome = new(Build(fitting), Cut: fitting < lines.Count, Next: NextFor(fitting));
    }

    private IEnumerable<LocalAgentV1Read> ProposeFileEditV2()
    {
        if (!Has(ProposeFileEdit))
        {
            Outcome = Fail(AgentToolValidation.PermissionDenied);
            yield break;
        }
        var path = Text("path");
        var target = Text("target");
        var validate = _arguments["validate"] is not JsonValue flag || flag.GetValueKind() != JsonValueKind.False;
        if (path is null && target is null)
        {
            // The attached tab is the default target; without it there is nothing to edit but a path.
            if (!_scope.CanEditBuffer)
            {
                Outcome = Fail(AgentToolValidation.InvalidArguments,
                    "Não há aba anexada para editar. Informe path (relativo ao workspace) ou mostre o código na resposta.");
                yield break;
            }
            target = "active_buffer";
        }
        var edits = Edits();
        var newContent = Text("new_content");
        var v1 = target is not null ? new JsonObject { ["target"] = target } : new JsonObject { ["path"] = path };
        if (_arguments["edits"] is JsonNode editsNode) v1["edits"] = editsNode.DeepClone();
        if (newContent is not null) v1["new_content"] = newContent;
        yield return Read(ProposeFileEdit, v1);
        if (Interrupted()) yield break;
        var receipt = Succeeded();
        var failure = receipt is null ? Last!.ErrorCode ?? "ExecutionFailed" : null;

        // The text the model may read (the attached buffer, or the file through read_file's read), only when needed:
        // the closest passage of a failed edit, or the code to check after a registered one.
        var needsBase = failure == ProposalErrors.EditNotApplicable && edits is not null ||
            failure is null && validate && newContent is null && IsCode(path);
        string? baseText = null;
        if (needsBase && target is not null) baseText = Redacted(_scope.Buffer);
        else if (needsBase && Has(ReadWorkspaceFile))
        {
            yield return Read(ReadWorkspaceFile, new JsonObject { ["path"] = path, ["lines"] = MaximumReadLines });
            if (Interrupted()) yield break;
            if (Succeeded() is { } window && TextsOf(window["lines"]) is var lines &&
                window["totalLines"] is JsonValue total && total.TryGetValue<int>(out var count) && count == lines.Count)
                baseText = string.Join('\n', lines);
        }

        if (failure is not null)
        {
            Outcome = failure == ProposalErrors.EditNotApplicable && baseText is not null && Passage(baseText, edits!) is { } passage
                ? Fail(failure, passage.Hint, passage.Text is null ? null : [passage.Text])
                : Fail(failure, PathHint(failure, path));
            yield break;
        }

        var data = new JsonObject { ["status"] = "registered" };
        foreach (var key in (string[])["added", "removed", "hunks"])
            if (receipt![key] is JsonNode number) data[key] = number.DeepClone();
        var code = !validate || !IsCode(path) ? null
            : newContent ?? (baseText is null ? null : AgentToolFileProposal.ApplyProposalEdits(baseText, edits, null, out _));
        if (code is not null)
        {
            foreach (var read in CheckCode(code, null)) yield return read;
            if (Done) yield break;
            var issues = _issues!;
            JsonObject Build(int count)
            {
                var built = data.DeepClone().AsObject();
                built["issues"] = Issues(code, issues, count);
                if (count < issues.Count) built["issuesOmitted"] = issues.Count - count;
                if (!_checkedSchema && _fieldsReason is not null) built["fieldsReason"] = _fieldsReason;
                return built;
            }
            var kept = Largest(issues.Count, count => LocalAgentToolResponseV2.MessageBytes(Build(count), count < issues.Count, null) <= _scope.MaximumBytes);
            data = Build(kept);
            Outcome = new(data, Cut: kept < issues.Count);
            yield break;
        }
        Outcome = new(data);
    }

    private IEnumerable<LocalAgentV1Read> CreateWorkspaceFileV2()
    {
        if (!Has(CreateWorkspaceFile))
        {
            Outcome = Fail(AgentToolValidation.PermissionDenied);
            yield break;
        }
        yield return Read(CreateWorkspaceFile, new JsonObject { ["path"] = Text("path"), ["content"] = Text("content") });
        if (Interrupted()) yield break;
        Outcome = Succeeded() is { } created
            ? new(new JsonObject { ["status"] = StringOf(created["status"]) ?? "created", ["path"] = StringOf(created["path"]), ["bytes"] = created["bytes"]?.DeepClone() })
            : Fail(Last!.ErrorCode ?? "ExecutionFailed");
    }

    private List<(string OldText, string NewText)>? Edits() =>
        _arguments["edits"] is JsonArray edits
            ? [.. edits.OfType<JsonObject>().Select(static edit => (StringOf(edit["old_text"]) ?? "", StringOf(edit["new_text"]) ?? ""))]
            : null;

    // The attached tab is a query tab; a workspace file is checked only when it is a script the shell runs.
    private static bool IsCode(string? path) =>
        path is null || path.EndsWith(".js", StringComparison.OrdinalIgnoreCase) || path.EndsWith(".mongodb", StringComparison.OrdinalIgnoreCase);

    private static string? Redacted(string? text)
    {
        try { return text is null ? null : AgentSecretRedaction.Redact(text) ?? ""; }
        catch (AgentRuntimeException) { return null; }
    }

    // A path error with the attached tab available points there: small models often derive a path from the tab's title.
    private string? PathHint(string code, string? path) =>
        path is not null && _scope.CanEditBuffer && code is ProposalErrors.NotFound or ProposalErrors.InvalidPath or
            ProposalErrors.OutsideWorkspace or ProposalErrors.NoWorkspace or ProposalErrors.TargetNotPermitted
            ? "Esse path não é um destino disponível. Para editar a aba anexada, omita path e target."
            : null;

    private static List<string> TextsOf(JsonNode? node) =>
        node is JsonArray array ? [.. array.Select(StringOf).OfType<string>()] : [];
}
