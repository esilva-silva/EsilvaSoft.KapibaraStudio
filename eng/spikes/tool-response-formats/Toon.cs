using System.Globalization;
using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace ToolResponseFormatSpike;

/// <summary>
/// Minimal TOON encoder/decoder written for this study from SPEC v4.4 (2026-10-08, MIT). It covers objects, primitive
/// inline arrays, tabular arrays (with nested field groups), keyed tabular objects and list form. It is NOT a
/// conformance-tested implementation: the official test suite was not run. Arrays of arrays are encoded but not decoded.
/// </summary>
internal static partial class Toon
{
    private sealed record Column(string Key, List<Column>? Children);

    // ---------------------------------------------------------------- encoder

    internal static string Encode(JsonNode? root, char delimiter)
    {
        var lines = new List<string>();
        switch (root)
        {
            case JsonObject obj: WriteFields(obj, 0, lines, delimiter); break;
            case JsonArray array: WriteArray("", array, 0, lines, delimiter, root: true); break;
            default: lines.Add(Primitive(root, delimiter)); break;
        }
        return string.Join('\n', lines);
    }

    private static string Indent(int depth) => new(' ', depth * 2);

    private static string Marker(char delimiter) => delimiter == ',' ? "" : delimiter.ToString();

    private static void WriteFields(JsonObject obj, int depth, List<string> lines, char delimiter)
    {
        foreach (var (key, value) in obj) WriteField(Indent(depth), depth, key, value, lines, delimiter);
    }

    // `lead` is what precedes the key on its line (indentation, or indentation + "- " for a list item's first field);
    // `depth` is the field's own depth: its children go to depth + 1.
    private static void WriteField(string lead, int depth, string key, JsonNode? value, List<string> lines, char delimiter)
    {
        var name = Key(key);
        switch (value)
        {
            case JsonObject obj when KeyedColumns(obj) is { } columns:
                lines.Add($"{lead}{name}[{obj.Count}:{Marker(delimiter)}]{{{Fields(columns, delimiter)}}}:");
                foreach (var (entry, row) in obj)
                    lines.Add($"{Indent(depth + 1)}{Key(entry)}: {string.Join(delimiter, Cells(row!.AsObject(), columns, delimiter))}");
                break;
            case JsonObject obj:
                lines.Add($"{lead}{name}:");
                WriteFields(obj, depth + 1, lines, delimiter);
                break;
            case JsonArray array:
                WriteArray(lead + name, array, depth, lines, delimiter, root: false);
                break;
            default:
                lines.Add($"{lead}{name}: {Primitive(value, delimiter)}");
                break;
        }
    }

    private static void WriteArray(string head, JsonArray array, int depth, List<string> lines, char delimiter, bool root,
        bool listItem = false)
    {
        var marker = Marker(delimiter);
        if (array.Count == 0)
        {
            lines.Add(listItem ? head + "[0]:" : root ? "[]" : head + ": []");
            return;
        }
        if (array.All(static item => item is null or JsonValue))
        {
            lines.Add($"{head}[{array.Count}{marker}]: {string.Join(delimiter, array.Select(item => Primitive(item, delimiter)))}");
            return;
        }
        if (array.All(static item => item is JsonObject { Count: > 0 }) &&
            TabularColumns([.. array.Select(static item => item!.AsObject())]) is { } columns)
        {
            lines.Add($"{head}[{array.Count}{marker}]{{{Fields(columns, delimiter)}}}:");
            foreach (var item in array)
                lines.Add(Indent(depth + 1) + string.Join(delimiter, Cells(item!.AsObject(), columns, delimiter)));
            return;
        }
        lines.Add($"{head}[{array.Count}{marker}]:");
        foreach (var item in array) WriteListItem(item, depth + 1, lines, delimiter);
    }

    private static void WriteListItem(JsonNode? item, int depth, List<string> lines, char delimiter)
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
                    WriteField(first ? indent + "- " : Indent(depth + 1), depth + 1, key, value, lines, delimiter);
                    first = false;
                }
                break;
            case JsonArray array:
                WriteArray(indent + "- ", array, depth, lines, delimiter, root: false, listItem: true);
                break;
            default:
                lines.Add(indent + "- " + Primitive(item, delimiter));
                break;
        }
    }

    private static List<Column>? KeyedColumns(JsonObject obj) =>
        obj.Count >= 2 && obj.All(static entry => entry.Value is JsonObject { Count: > 0 })
            ? TabularColumns([.. obj.Select(static entry => entry.Value!.AsObject())])
            : null;

    private static List<Column>? TabularColumns(IReadOnlyList<JsonObject> rows)
    {
        if (rows.Count == 0 || rows.Any(static row => row.Count == 0)) return null;
        var keys = rows[0].Select(static entry => entry.Key).ToList();
        var keySet = keys.ToHashSet(StringComparer.Ordinal);
        if (rows.Any(row => row.Count != keys.Count || !row.All(entry => keySet.Contains(entry.Key)))) return null;
        var columns = new List<Column>();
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

    private static string Fields(List<Column> columns, char delimiter) =>
        string.Join(delimiter, columns.Select(column =>
            Key(column.Key) + (column.Children is { } children ? "{" + Fields(children, delimiter) + "}" : "")));

    private static IEnumerable<string> Cells(JsonObject row, List<Column> columns, char delimiter)
    {
        foreach (var column in columns)
        {
            if (column.Children is { } children)
                foreach (var cell in Cells(row[column.Key]!.AsObject(), children, delimiter)) yield return cell;
            else yield return Primitive(row[column.Key], delimiter);
        }
    }

    [GeneratedRegex("^[A-Za-z_][A-Za-z0-9_.]*$")]
    private static partial Regex UnquotedKey();

    [GeneratedRegex("^[+-]?[0-9]+(?:\\.[0-9]+)?(?:e[+-]?[0-9]+)?$", RegexOptions.IgnoreCase)]
    private static partial Regex NumericLike();

    [GeneratedRegex("^-?(?:0|[1-9][0-9]*)(?:\\.[0-9]+)?(?:[eE][+-]?[0-9]+)?$")]
    private static partial Regex DecoderNumber();

    private static string Key(string key) => UnquotedKey().IsMatch(key) ? key : Quote(key);

    private static string Primitive(JsonNode? node, char delimiter)
    {
        if (node is null) return "null";
        var value = node.AsValue();
        return value.GetValueKind() switch
        {
            System.Text.Json.JsonValueKind.True => "true",
            System.Text.Json.JsonValueKind.False => "false",
            System.Text.Json.JsonValueKind.Number => CanonicalNumber(value.ToJsonString()),
            System.Text.Json.JsonValueKind.String => StringValue(value.GetValue<string>(), delimiter),
            _ => "null",
        };
    }

    private static string StringValue(string text, char delimiter)
    {
        var quote = text.Length == 0 || char.IsWhiteSpace(text[0]) || char.IsWhiteSpace(text[^1]) ||
            text is "true" or "false" or "null" || NumericLike().IsMatch(text) || text[0] is '-' or '#' ||
            text.Any(character => character is ':' or '"' or '\\' or '[' or ']' or '{' or '}' || character < ' ' || character == delimiter);
        return quote ? Quote(text) : text;
    }

    private static string Quote(string text)
    {
        var builder = new StringBuilder("\"");
        foreach (var character in text)
        {
            builder.Append(character switch
            {
                '\\' => "\\\\",
                '"' => "\\\"",
                '\n' => "\\n",
                '\r' => "\\r",
                '\t' => "\\t",
                < ' ' => "\\u" + ((int)character).ToString("x4", CultureInfo.InvariantCulture),
                _ => character.ToString(),
            });
        }
        return builder.Append('"').ToString();
    }

    // SPEC §3: canonical decimal in [1e-6, 1e21), no trailing fractional zeros, 1.0 → 1, -0 → 0, NaN/±Inf → null.
    // Integers are kept as written (lossless beyond 2^53, which the spec allows as a documented choice).
    internal static string CanonicalNumber(string raw)
    {
        if (!raw.Contains('.') && !raw.Contains('e') && !raw.Contains('E')) return raw == "-0" ? "0" : raw;
        var value = double.Parse(raw, NumberStyles.Float, CultureInfo.InvariantCulture);
        if (double.IsNaN(value) || double.IsInfinity(value)) return "null";
        if (value == 0) return "0";
        var shortest = value.ToString("R", CultureInfo.InvariantCulture);
        var magnitude = Math.Abs(value);
        if (magnitude is >= 1e-6 and < 1e21)
            return decimal.Parse(shortest, NumberStyles.Float, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture);
        var exponentAt = shortest.IndexOfAny(['E', 'e']);
        if (exponentAt < 0) return shortest;
        var exponent = int.Parse(shortest.AsSpan(exponentAt + 1), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture);
        return shortest[..exponentAt] + "e" + (exponent < 0 ? "-" : "+") + Math.Abs(exponent).ToString(CultureInfo.InvariantCulture);
    }

    // ---------------------------------------------------------------- decoder

    private sealed record Line(int Depth, string Text);

    internal static JsonNode? Decode(string text)
    {
        var lines = text.Split('\n').Where(static line => line.Length > 0)
            .Select(static line => new Line((line.Length - line.TrimStart(' ').Length) / 2, line.TrimStart(' '))).ToList();
        if (lines.Count == 0) return new JsonObject();
        var index = 0;
        if (lines[0].Text.StartsWith('['))
        {
            var header = lines[0].Text;
            index = 1;
            return ParseHeaderValue(header, 0, lines, ref index);
        }
        if (lines.Count == 1 && !IsKeyLine(lines[0].Text)) return ParsePrimitive(lines[0].Text);
        return ParseObject(0, lines, ref index);
    }

    private static JsonObject ParseObject(int depth, List<Line> lines, ref int index)
    {
        var obj = new JsonObject();
        while (index < lines.Count && lines[index].Depth == depth)
        {
            var text = lines[index].Text;
            index++;
            ParseEntryInto(obj, text, depth, lines, ref index);
        }
        return obj;
    }

    private static void ParseEntryInto(JsonObject obj, string text, int depth, List<Line> lines, ref int index)
    {
        var (key, rest) = SplitKey(text);
        if (rest.StartsWith('['))
        {
            obj[key] = ParseHeaderValue(rest, depth, lines, ref index);
            return;
        }
        // rest starts with ':'
        var after = rest[1..];
        if (after.Length == 0)
            obj[key] = index < lines.Count && lines[index].Depth > depth ? ParseObject(depth + 1, lines, ref index) : new JsonObject();
        else if (after == " []") obj[key] = new JsonArray();
        else obj[key] = ParsePrimitive(after[1..]);
    }

    // `header` starts at '['; content rows/items are at depth + 1.
    private static JsonNode ParseHeaderValue(string header, int depth, List<Line> lines, ref int index)
    {
        var close = header.IndexOf(']', StringComparison.Ordinal);
        var inside = header[1..close];
        var keyed = false;
        var delimiter = ',';
        if (inside.EndsWith('\t') || inside.EndsWith('|')) { delimiter = inside[^1]; inside = inside[..^1]; }
        if (inside.EndsWith(':')) { keyed = true; inside = inside[..^1]; }
        var count = int.Parse(inside, CultureInfo.InvariantCulture);
        var rest = header[(close + 1)..];
        List<Column>? columns = null;
        if (rest.StartsWith('{'))
        {
            var position = 0;
            columns = ParseFields(rest, ref position, delimiter);
            rest = rest[position..];
        }
        // rest is ":" or ": inline"
        var inline = rest.Length > 1 ? rest[2..] : null;
        if (keyed && columns is not null)
        {
            var obj = new JsonObject();
            for (var row = 0; row < count; row++)
            {
                var (entry, cells) = SplitKey(lines[index++].Text);
                obj[entry] = Unflatten(SplitCells(cells[2..], delimiter), columns);
            }
            return obj;
        }
        var array = new JsonArray();
        if (columns is not null)
        {
            for (var row = 0; row < count; row++) array.Add(Unflatten(SplitCells(lines[index++].Text, delimiter), columns));
            return array;
        }
        if (inline is not null)
        {
            foreach (var cell in SplitCells(inline, delimiter)) array.Add(ParsePrimitive(cell));
            return array;
        }
        for (var item = 0; item < count; item++) array.Add(ParseListItem(depth + 1, lines, ref index));
        return array;
    }

    private static JsonNode? ParseListItem(int depth, List<Line> lines, ref int index)
    {
        var text = lines[index++].Text;
        if (text == "-") return new JsonObject();
        var after = text[2..];
        if (after.StartsWith('[')) return ParseHeaderValue(after, depth, lines, ref index);
        if (!IsKeyLine(after)) return ParsePrimitive(after);
        var obj = new JsonObject();
        ParseEntryInto(obj, after, depth + 1, lines, ref index);
        while (index < lines.Count && lines[index].Depth == depth + 1)
        {
            var field = lines[index++].Text;
            ParseEntryInto(obj, field, depth + 1, lines, ref index);
        }
        return obj;
    }

    private static List<Column> ParseFields(string text, ref int position, char delimiter)
    {
        // text[position] == '{'
        position++;
        var columns = new List<Column>();
        while (text[position] != '}')
        {
            string key;
            if (text[position] == '"')
            {
                var end = QuotedEnd(text, position);
                key = Unquote(text[position..(end + 1)]);
                position = end + 1;
            }
            else
            {
                var start = position;
                while (text[position] != '{' && text[position] != '}' && text[position] != delimiter) position++;
                key = text[start..position];
            }
            List<Column>? children = null;
            if (text[position] == '{') children = ParseFields(text, ref position, delimiter);
            columns.Add(new(key, children));
            if (text[position] == delimiter) position++;
        }
        position++;
        return columns;
    }

    private static JsonObject Unflatten(List<string> cells, List<Column> columns)
    {
        var position = 0;
        return Build(columns);

        JsonObject Build(List<Column> level)
        {
            var obj = new JsonObject();
            foreach (var column in level)
                obj[column.Key] = column.Children is { } children ? Build(children) : ParsePrimitive(cells[position++]);
            return obj;
        }
    }

    private static bool IsKeyLine(string text)
    {
        if (text.StartsWith('"'))
        {
            var end = QuotedEnd(text, 0);
            return end + 1 < text.Length && text[end + 1] is ':' or '[';
        }
        var colon = text.IndexOf(':', StringComparison.Ordinal);
        var bracket = text.IndexOf('[', StringComparison.Ordinal);
        return colon > 0 || bracket > 0;
    }

    private static (string Key, string Remainder) SplitKey(string text)
    {
        if (text.StartsWith('"'))
        {
            var end = QuotedEnd(text, 0);
            return (Unquote(text[..(end + 1)]), text[(end + 1)..]);
        }
        var stop = text.IndexOfAny([':', '[']);
        return (text[..stop], text[stop..]);
    }

    private static int QuotedEnd(string text, int start)
    {
        for (var position = start + 1; position < text.Length; position++)
        {
            if (text[position] == '\\') position++;
            else if (text[position] == '"') return position;
        }
        throw new FormatException("Unterminated string.");
    }

    private static List<string> SplitCells(string text, char delimiter)
    {
        var cells = new List<string>();
        var start = 0;
        for (var position = 0; position < text.Length; position++)
        {
            if (text[position] == '"') position = QuotedEnd(text, position);
            else if (text[position] == delimiter)
            {
                cells.Add(text[start..position]);
                start = position + 1;
            }
        }
        cells.Add(text[start..]);
        return cells;
    }

    private static JsonNode? ParsePrimitive(string text)
    {
        if (text.StartsWith('"')) return JsonValue.Create(Unquote(text));
        if (text == "null") return null;
        if (text is "true" or "false") return JsonValue.Create(text == "true");
        return DecoderNumber().IsMatch(text) ? JsonNode.Parse(text) : JsonValue.Create(text);
    }

    private static string Unquote(string quoted)
    {
        var builder = new StringBuilder();
        for (var position = 1; position < quoted.Length - 1; position++)
        {
            var character = quoted[position];
            if (character != '\\')
            {
                builder.Append(character);
                continue;
            }
            var next = quoted[++position];
            builder.Append(next switch
            {
                'n' => "\n",
                'r' => "\r",
                't' => "\t",
                'u' => ((char)int.Parse(quoted.AsSpan(position + 1, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture)).ToString(),
                _ => next.ToString(),
            });
            if (next == 'u') position += 4;
        }
        return builder.ToString();
    }
}
