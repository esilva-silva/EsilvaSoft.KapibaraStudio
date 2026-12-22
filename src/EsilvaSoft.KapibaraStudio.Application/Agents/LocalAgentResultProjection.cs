using System.Text.Json.Nodes;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;

/// <summary>Projection and dot paths of the captured documents of <c>get_results</c>, over their Extended JSON form.</summary>
internal static class LocalAgentResultProjection
{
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
}
