using System.Text.Json.Nodes;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using static EsilvaSoft.KapibaraStudio.Application.Agents.AgentProductToolNames;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;

/// <summary>
/// Package 4 of kapibara-tools-v2: <c>validate_query</c> checks code locally (<see cref="LocalAgentQueryValidator"/>),
/// reading only the cached schema of its target through <c>get_cached_schema</c> when the plan has it, and
/// <c>mongo_reference</c> answers from the language catalog (<see cref="LocalAgentMongoReference"/>) without any read.
/// </summary>
internal sealed partial class LocalAgentToolV2Run
{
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
}
