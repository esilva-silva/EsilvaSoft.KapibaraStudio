using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;

/// <summary>
/// Encoder of the TOON subset used by local agent tool results (TOON v4.4, comma delimiter): objects, inline arrays of
/// primitives, tabular arrays (with nested field groups such as EJSON wrappers), keyed tabular objects and list form.
/// The Studio never decodes TOON; the model reads it. Beyond the spec, every less-than and greater-than sign is written
/// as a unicode escape inside a quoted string, so data can never spell a chat control token.
/// </summary>
internal static partial class LocalAgentToonEncoder
{
    private const char Delimiter = ',';

    internal sealed record Column(string Key, IReadOnlyList<Column>? Children);

    public static string Encode(JsonObject root)
    {
        var lines = new List<string>();
        WriteFields(root, 0, lines);
        return string.Join('\n', lines);
    }

    /// <summary>Columns of a uniform array of objects with primitive leaves (or uniform nested objects); null otherwise.</summary>
    internal static IReadOnlyList<Column>? TabularColumns(IReadOnlyList<JsonObject> rows)
    {
        if (rows.Count == 0 || rows.Any(static row => row.Count == 0)) return null;
        var keys = rows[0].Select(static entry => entry.Key).ToList();
        var keySet = keys.ToHashSet(StringComparer.Ordinal);
        if (rows.Any(row => row.Count != keys.Count || !row.All(entry => keySet.Contains(entry.Key)))) return null;
        var columns = new List<Column>(keys.Count);
        foreach (var key in keys)
        {
            var values = rows.Select(row => row[key]).ToList();
            if (values.All(static value => value is null or JsonValue)) columns.Add(new(key, null));
            else if (values.All(static value => value is JsonObject { Count: > 0 }) &&
                TabularColumns([.. values.Select(static value => value!.AsObject())]) is { } children)
                columns.Add(new(key, children));
            else return null;
        }
        return columns;
    }

    private static string Indent(int depth) => new(' ', depth * 2);

    private static void WriteFields(JsonObject obj, int depth, List<string> lines)
    {
        foreach (var (key, value) in obj) WriteField(Indent(depth), depth, key, value, lines);
    }

    // `lead` precedes the key on its line (indentation, or indentation + "- " for a list item's first field).
    private static void WriteField(string lead, int depth, string key, JsonNode? value, List<string> lines)
    {
        var name = Key(key);
        switch (value)
        {
            case JsonObject obj when KeyedColumns(obj) is { } columns:
                lines.Add($"{lead}{name}[{obj.Count}:]{{{Fields(columns)}}}:");
                foreach (var (entry, row) in obj)
                    lines.Add($"{Indent(depth + 1)}{Key(entry)}: {string.Join(Delimiter, Cells(row!.AsObject(), columns))}");
                break;
            case JsonObject obj:
                lines.Add($"{lead}{name}:");
                WriteFields(obj, depth + 1, lines);
                break;
            case JsonArray array:
                WriteArray(lead + name, array, depth, lines, listItem: false);
                break;
            default:
                lines.Add($"{lead}{name}: {Primitive(value)}");
                break;
        }
    }

    private static void WriteArray(string head, JsonArray array, int depth, List<string> lines, bool listItem)
    {
        if (array.Count == 0)
        {
            lines.Add(listItem ? head + "[0]:" : head + ": []");
            return;
        }
        if (array.All(static item => item is null or JsonValue))
        {
            lines.Add($"{head}[{array.Count}]: {string.Join(Delimiter, array.Select(Primitive))}");
            return;
        }
        if (array.All(static item => item is JsonObject { Count: > 0 }) &&
            TabularColumns([.. array.Select(static item => item!.AsObject())]) is { } columns)
        {
            lines.Add($"{head}[{array.Count}]{{{Fields(columns)}}}:");
            foreach (var item in array)
                lines.Add(Indent(depth + 1) + string.Join(Delimiter, Cells(item!.AsObject(), columns)));
            return;
        }
        lines.Add($"{head}[{array.Count}]:");
        foreach (var item in array) WriteListItem(item, depth + 1, lines);
    }

    private static void WriteListItem(JsonNode? item, int depth, List<string> lines)
    {
        var indent = Indent(depth);
        switch (item)
        {
            case JsonObject { Count: 0 }:
                lines.Add(indent + "-");
                break;
            case JsonObject obj:
                var first = true;
                foreach (var (key, value) in obj)
                {
                    WriteField(first ? indent + "- " : Indent(depth + 1), depth + 1, key, value, lines);
                    first = false;
                }
                break;
            case JsonArray array:
                WriteArray(indent + "- ", array, depth, lines, listItem: true);
                break;
            default:
                lines.Add(indent + "- " + Primitive(item));
                break;
        }
    }

    private static IReadOnlyList<Column>? KeyedColumns(JsonObject obj) =>
        obj.Count >= 2 && obj.All(static entry => entry.Value is JsonObject { Count: > 0 })
            ? TabularColumns([.. obj.Select(static entry => entry.Value!.AsObject())])
            : null;

    private static string Fields(IReadOnlyList<Column> columns) =>
        string.Join(Delimiter, columns.Select(column =>
            Key(column.Key) + (column.Children is { } children ? "{" + Fields(children) + "}" : "")));

    private static IEnumerable<string> Cells(JsonObject row, IReadOnlyList<Column> columns)
    {
        foreach (var column in columns)
        {
            if (column.Children is { } children)
                foreach (var cell in Cells(row[column.Key]!.AsObject(), children)) yield return cell;
            else yield return Primitive(row[column.Key]);
        }
    }

    [GeneratedRegex("^[A-Za-z_][A-Za-z0-9_.]*$")]
    private static partial Regex UnquotedKey();

    [GeneratedRegex("^[+-]?[0-9]+(?:\\.[0-9]+)?(?:e[+-]?[0-9]+)?$", RegexOptions.IgnoreCase)]
    private static partial Regex NumericLike();

    private static string Key(string key) => UnquotedKey().IsMatch(key) ? key : Quote(key);

    private static string Primitive(JsonNode? node)
    {
        if (node is null) return "null";
        var value = node.AsValue();
        return value.GetValueKind() switch
        {
            JsonValueKind.True => "true",
            JsonValueKind.False => "false",
            JsonValueKind.Number => CanonicalNumber(value.ToJsonString()),
            JsonValueKind.String => StringValue(value.GetValue<string>()),
            _ => "null",
        };
    }

    private static string StringValue(string text)
    {
        var quote = text.Length == 0 || char.IsWhiteSpace(text[0]) || char.IsWhiteSpace(text[^1]) ||
            text is "true" or "false" or "null" || NumericLike().IsMatch(text) || text[0] is '-' or '#' ||
            text.Any(static character => character is ':' or '"' or '\\' or '[' or ']' or '{' or '}' or '<' or '>' or Delimiter
                || char.IsControl(character));
        return quote ? Quote(text) : text;
    }

    private static string Quote(string text)
    {
        var builder = new StringBuilder(text.Length + 2).Append('"');
        foreach (var character in text)
        {
            switch (character)
            {
                case '\\': builder.Append("\\\\"); break;
                case '"': builder.Append("\\\""); break;
                case '\n': builder.Append("\\n"); break;
                case '\r': builder.Append("\\r"); break;
                case '\t': builder.Append("\\t"); break;
                case '<': builder.Append("\\u003C"); break;
                case '>': builder.Append("\\u003E"); break;
                default:
                    if (char.IsControl(character))
                        builder.Append("\\u").Append(((int)character).ToString("X4", CultureInfo.InvariantCulture));
                    else builder.Append(character);
                    break;
            }
        }
        return builder.Append('"').ToString();
    }

    // TOON §3: canonical decimal in [1e-6, 1e21), no trailing fractional zeros, -0 → 0, NaN/±Inf → null. Integers stay
    // as written (lossless beyond 2^53). BSON documents reach here as canonical EJSON, whose numbers are strings, so the
    // integer/double distinction of document values is never affected.
    internal static string CanonicalNumber(string raw)
    {
        if (!raw.Contains('.') && !raw.Contains('e') && !raw.Contains('E')) return raw == "-0" ? "0" : raw;
        var value = double.Parse(raw, NumberStyles.Float, CultureInfo.InvariantCulture);
        if (double.IsNaN(value) || double.IsInfinity(value)) return "null";
        if (value == 0) return "0";
        var shortest = value.ToString("R", CultureInfo.InvariantCulture);
        if (Math.Abs(value) is >= 1e-6 and < 1e21)
            return decimal.Parse(shortest, NumberStyles.Float, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture);
        var exponentAt = shortest.IndexOfAny(['E', 'e']);
        if (exponentAt < 0) return shortest;
        var exponent = int.Parse(shortest.AsSpan(exponentAt + 1), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture);
        return shortest[..exponentAt] + "e" + (exponent < 0 ? "-" : "+") + Math.Abs(exponent).ToString(CultureInfo.InvariantCulture);
    }
}
