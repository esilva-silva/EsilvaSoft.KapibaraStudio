using System.Globalization;
using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

/// <summary>
/// Test-only TOON decoder (subset of TOON v4.4, ported from the format study spike) used to prove that what the local
/// agent sends as TOON reads back as the same tree. The product never decodes TOON.
/// </summary>
internal static partial class ToonTestDecoder
{
    private sealed record Column(string Key, List<Column>? Children);

    [GeneratedRegex("^-?(?:0|[1-9][0-9]*)(?:\\.[0-9]+)?(?:[eE][+-]?[0-9]+)?$")]
    private static partial Regex DecoderNumber();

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
