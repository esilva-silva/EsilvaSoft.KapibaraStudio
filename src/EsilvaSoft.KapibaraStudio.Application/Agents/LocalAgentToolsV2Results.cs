using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using static EsilvaSoft.KapibaraStudio.Application.Agents.AgentProductToolNames;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;

/// <summary>
/// The package 3 tools: <c>get_results</c>, <c>summarize_results</c> and <c>get_diagnostics</c>, composed over reads of
/// get_query_results and get_query_diagnostics of the plan. They read only the human execution captured in the tab, never
/// MongoDB, and build their answer for the budget: whole documents, the most frequent fields, the last log lines.
/// </summary>
internal sealed partial class LocalAgentToolV2Run
{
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
        ResultsPageData? page = null;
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
        var fields = CompactFields(schema.Descendants().Select(static node => new ObservedField(node.Path, node.PrimaryType,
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

    private sealed record ResultsPageData(IReadOnlyList<JsonNode?> Documents, IReadOnlyList<string> Raw, int Sets, bool HasMore, bool Truncated,
        bool SourceCut);

    // One get_query_results page, or the outcome that ends the call: no capture, a result index past the sets, a refusal.
    private ResultsPageData? ResultsPage()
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

    /// <summary>
    /// The document reduced to <paramref name="fields"/> (dot paths, through arrays of documents), like a MongoDB inclusion
    /// projection without the implicit <c>_id</c>. Values keep their Extended JSON form.
    /// </summary>
    internal static JsonObject Project(JsonObject document, IReadOnlyList<string> fields)
    {
        var projected = new JsonObject();
        foreach (var field in fields) Project(document, projected, field.Split('.'), 0);
        return projected;
    }

    private static void Project(JsonObject source, JsonObject target, string[] segments, int index)
    {
        var name = segments[index];
        if (!source.TryGetPropertyValue(name, out var value)) return;
        if (index == segments.Length - 1 || IsExtendedJson(value))
        {
            if (index == segments.Length - 1) target[name] = value?.DeepClone();
            return;
        }
        switch (value)
        {
            case JsonObject child:
                var into = target[name] as JsonObject;
                var created = into is null;
                into ??= [];
                Project(child, into, segments, index + 1);
                if (created && into.Count > 0) target[name] = into;
                break;
            case JsonArray items:
                // Elements line up with the ones another path already projected; non-documents are left out.
                var elements = items.OfType<JsonObject>().ToList();
                var existing = target[name] as JsonArray;
                var slots = existing?.Count == elements.Count ? existing.Select(static slot => slot as JsonObject ?? []).ToList()
                    : [.. elements.Select(static _ => new JsonObject())];
                for (var i = 0; i < elements.Count; i++) Project(elements[i], slots[i], segments, index + 1);
                if (existing is null && slots.Any(static slot => slot.Count > 0))
                    target[name] = new JsonArray([.. slots.Where(static slot => slot.Count > 0)]);
                break;
        }
    }

    // {"$oid":...}, {"$date":...}: a value, not a document to descend into.
    private static bool IsExtendedJson(JsonNode? node) =>
        node is JsonObject { Count: 1 } single && single.First().Key.StartsWith('$');

    /// <summary>Dot paths of a document, objects included, through arrays of documents; Extended JSON values are leaves.</summary>
    internal static IEnumerable<string> PathsOf(JsonObject document, string prefix)
    {
        foreach (var (name, value) in document)
        {
            var path = prefix.Length == 0 ? name : prefix + "." + name;
            yield return path;
            if (IsExtendedJson(value)) continue;
            var nested = value switch
            {
                JsonObject child => PathsOf(child, path),
                JsonArray items => items.OfType<JsonObject>().Where(static item => !IsExtendedJson(item)).SelectMany(item => PathsOf(item, path)),
                _ => [],
            };
            foreach (var inner in nested) yield return inner;
        }
    }

    // "100%" only when every document has the field; a rare field still shows at least 1%.
    private static string Percent(double occurrence) =>
        (occurrence >= 1 ? 100 : Math.Clamp((int)Math.Floor(occurrence * 100), 1, 99)).ToString(CultureInfo.InvariantCulture) + "%";
}
