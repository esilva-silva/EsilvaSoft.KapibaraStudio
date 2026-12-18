using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using static EsilvaSoft.KapibaraStudio.Application.Agents.AgentProductToolNames;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;

/// <summary>One read of a v1 tool of the turn plan, made on behalf of a v2 call.</summary>
internal sealed record LocalAgentV1Read(string Name, string ArgumentsJson);

/// <summary>
/// What a v2 call may read. The connection is the one of the captured tab and never reaches the model. The tab's database
/// and collection are the implicit scope only when the user sends the tab metadata; otherwise the model names them.
/// </summary>
internal sealed record LocalAgentToolV2Scope(
    Guid? ConnectionId, string? Database, string? Collection, IReadOnlySet<string> PlanTools, bool CanEditBuffer, int MaximumBytes,
    string? Buffer = null)
{
    public static LocalAgentToolV2Scope From(AgentTurnRequest request, IEnumerable<string> planTools, bool canEditBuffer, int maximumBytes)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(planTools);
        var tab = request.WorkspaceContext;
        var tabMetadata = request.Permissions?.DataSending.TabMetadata == true;
        Guid? connection = Guid.TryParse(tab?.ConnectionId, out var id) && id != Guid.Empty ? id : null;
        return new(connection, tabMetadata ? NameOrNull(tab?.DatabaseName) : null, tabMetadata ? NameOrNull(tab?.CollectionName) : null,
            planTools.ToHashSet(StringComparer.Ordinal), canEditBuffer, maximumBytes, canEditBuffer ? tab?.BufferText : null);
    }

    private static string? NameOrNull(string? name) => string.IsNullOrWhiteSpace(name) ? null : name;
}

/// <summary>What a composed v2 call answers: data (with <c>cut</c> and its own <c>next</c>) or an error with candidates.</summary>
internal sealed record LocalAgentToolV2Outcome(
    JsonObject? Data, bool Cut = false, JsonObject? Next = null, string? ErrorCode = null, string? Hint = null,
    IReadOnlyList<string>? Candidates = null)
{
    public bool Cancelled => ErrorCode == LocalAgentToolsV2.CancelledCode;
}

/// <summary>Error codes and limits of the v2 metadata tools (see <c>docs/MVP/contratos/tools-agentes-v2.md#erros</c>).</summary>
internal static class LocalAgentToolsV2
{
    public const string NoTarget = "NoTarget";
    public const string UnknownCollection = "UnknownCollection";
    public const string UnknownDatabase = "UnknownDatabase";
    public const string UnknownField = "UnknownField";
    public const string NoCapturedExecution = "NoCapturedExecution";
    public const string UnknownName = "UnknownName";
    public const string CancelledCode = "Cancelled";

    /// <summary>The tools of package 2: the target's metadata, composed over the v1 metadata reads.</summary>
    public static readonly IReadOnlySet<string> Metadata = new HashSet<string>(StringComparer.Ordinal)
    {
        AgentToolCatalogV2.DescribeTarget, AgentToolCatalogV2.FindFields, AgentToolCatalogV2.ListNames, AgentToolCatalogV2.GetIndexesV2,
    };

    /// <summary>The tools of package 3: the captured execution, composed over get_query_results and get_query_diagnostics.</summary>
    public static readonly IReadOnlySet<string> Results = new HashSet<string>(StringComparer.Ordinal)
    {
        AgentToolCatalogV2.SummarizeResults, AgentToolCatalogV2.GetResults, AgentToolCatalogV2.GetDiagnostics,
    };

    /// <summary>The tools of package 4: a local check of code over the cached schema, and the offline language reference.</summary>
    public static readonly IReadOnlySet<string> Query = new HashSet<string>(StringComparer.Ordinal)
    {
        AgentToolCatalogV2.ValidateQuery, AgentToolCatalogV2.MongoReference,
    };

    /// <summary>The tools of package 5: workspace files, over read_workspace_file, propose_file_edit and create_workspace_file.</summary>
    public static readonly IReadOnlySet<string> Files = new HashSet<string>(StringComparer.Ordinal)
    {
        AgentToolCatalogV2.ReadFile, ProposeFileEdit, CreateWorkspaceFile,
    };

    /// <summary>Every v2 tool the session composes over v1 reads (mongo_reference with none).</summary>
    public static readonly IReadOnlySet<string> Composed =
        new HashSet<string>(Metadata.Concat(Results).Concat(Query).Concat(Files), StringComparer.Ordinal);

    /// <summary>Bytes of <c>{"ok":true,"cut":true,"next":null,"data":}</c> plus slack: what the data leaves to the envelope.</summary>
    internal const int EnvelopeBytes = 48;
}

/// <summary>
/// One call of a <c>kapibara-tools-v2</c> metadata tool, made of reads of the v1 tools that are its sources. The session
/// enumerates <see cref="Reads"/>, sends each one through the runtime exactly like a v1 call (same gates, quota, audit and
/// release checks) and stores its result in <see cref="Last"/> before asking for the next read. Only v1 tools of the turn
/// plan are read, so a v2 call never reaches more than the plan allows. The answer is built for the byte budget: the
/// least frequent fields go first, then indexes, and lists are cut at whole names with <c>next</c> pointing after them.
/// </summary>
internal sealed partial class LocalAgentToolV2Run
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

        var fields = (IReadOnlyList<SchemaField>?)null;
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

        var indexes = new Indexes();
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
        var indexes = new Indexes();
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

    private sealed class Indexes
    {
        public List<string> Items { get; } = [];
        public bool Cut { get; set; }
        public string? Reason { get; set; }
    }

    // Regular and search indexes the plan allows. A kind the plan does not allow is reported, never read some other way.
    private IEnumerable<LocalAgentV1Read> ReadIndexes(string kind, Indexes indexes)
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

    internal sealed record SchemaField(string Path, string Compact, double Occurrence);

    /// <summary>
    /// The cached schema in the compact format of <c>editor-context-v2</c>: <c>caminho:tipo</c>, <c>[]</c> after an array,
    /// the observed types joined by <c>|</c> (main first) and <c>?</c> below 100% occurrence; most frequent first.
    /// </summary>
    private static (IReadOnlyList<SchemaField>? Fields, string? Reason, bool Cut) ReadSchema(JsonObject? cached, string? errorCode, JsonObject header)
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
            .Select(static item => new ObservedField(item.Path!, item.Primary!,
                item.Item["types"] is JsonArray observed
                    ? [.. observed.OfType<JsonObject>().Select(static type => (StringOf(type["type"]),
                        type["count"] is JsonValue count && count.TryGetValue<long>(out var n) ? n : 0)).Where(static type => type.Item1 is not null)
                        .Select(static type => (type.Item1!, type.Item2))]
                    : [],
                item.Item["occurrence"] is JsonValue value && value.TryGetValue<double>(out var share) ? share : 1));
        return (CompactFields(raw), null, IsTrue(cached["truncated"]));
    }

    /// <summary>A field as the schema sources report it: path, main type, observed types with counts and occurrence.</summary>
    internal sealed record ObservedField(string Path, string Primary, IReadOnlyList<(string Type, long Count)> Types, double Occurrence);

    /// <summary>
    /// Fields in the compact format of <c>editor-context-v2</c>: <c>caminho:tipo</c>, <c>[]</c> after an array, the observed
    /// types joined by <c>|</c> (main first) and <c>?</c> below 100% occurrence; most frequent first, then by path.
    /// </summary>
    internal static List<SchemaField> CompactFields(IEnumerable<ObservedField> observed)
    {
        var raw = observed.ToList();
        var arrays = raw.Where(static item => AutocompleteTargetField.ContractType(item.Primary) == "array")
            .Select(static item => item.Path).ToHashSet(StringComparer.Ordinal);
        var fields = new List<SchemaField>(raw.Count);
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

    private sealed record NamePage(IReadOnlyList<string> Items, bool Truncated);

    private static NamePage? Names(JsonObject? page) =>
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
}
