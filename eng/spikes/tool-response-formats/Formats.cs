using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using MongoDB.Bson;
using MongoDB.Bson.IO;

namespace ToolResponseFormatSpike;

/// <summary>EJSON data model of a record payload. Metadata scenarios use plain JSON (<see cref="None"/>).</summary>
internal enum DataModel { None, Canonical, Relaxed }

/// <summary>One textual representation. <c>Decode</c> is null when the study has no decoder for it.</summary>
internal sealed record Format(string Name, Func<Payload, string?> Encode, Func<string, Payload, JsonNode?>? Decode);

/// <summary>The payload of one scenario under one data model, in every shape the formats need.</summary>
internal sealed class Payload
{
    public required Scenario Scenario { get; init; }
    public required DataModel Model { get; init; }
    /// <summary>Structured payload: tool output object (records wrapped like get_query_results).</summary>
    public required JsonObject Tree { get; init; }
    /// <summary>The record list for delimited formats, or null for metadata without a natural table.</summary>
    public JsonArray? Records { get; init; }
    /// <summary>Scalar fields of <see cref="Tree"/> that delimited formats put on a header line.</summary>
    public required string Flags { get; init; }
    /// <summary>EJSON string of each document, as the Studio captures it (records only).</summary>
    public IReadOnlyList<string>? DocumentStrings { get; init; }
}

internal static partial class Formats
{
    internal static readonly JsonSerializerOptions Compact = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
    internal static readonly JsonSerializerOptions Indented = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping, WriteIndented = true };
    // Same options as AgentToolValidation.SerializerOptions (snapshot reader).
    private static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web);

    internal static readonly Format[] All =
    [
        new("json-indent", payload => payload.Tree.ToJsonString(Indented), static (text, _) => JsonNode.Parse(text)),
        new("json-compact", payload => payload.Tree.ToJsonString(Compact), static (text, _) => JsonNode.Parse(text)),
        new("v1-local", V1Local, null),
        new("v2-envelope", payload => new JsonObject { ["ok"] = true, ["cut"] = false, ["next"] = null, ["data"] = payload.Tree.DeepClone() }
            .ToJsonString(Compact), static (text, _) => JsonNode.Parse(text)!["data"]?.DeepClone()),
        new("toon", payload => Toon.Encode(payload.Tree, ','), static (text, _) => Toon.Decode(text)),
        new("toon-tab", payload => Toon.Encode(payload.Tree, '\t'), static (text, _) => Toon.Decode(text)),
        new("csv", payload => Delimited(payload, ','), static (text, payload) => DecodeDelimited(text, payload, ',')),
        new("tsv", payload => Delimited(payload, '\t'), static (text, payload) => DecodeDelimited(text, payload, '\t')),
        new("markdown", Markdown, null),
        new("yaml", payload => Yaml(payload.Tree), null),
        new("plain-text", payload => payload.Scenario.PlainText, null),
    ];

    /// <summary>Short instruction a prompt would need so the model reads the format; JSON needs none.</summary>
    internal static string Instruction(string format) => format switch
    {
        "toon" or "toon-tab" =>
            "Resultados de ferramentas podem vir em TOON: `chave: valor` com indentação de 2 espaços; `lista[N]: a,b` é um array; " +
            "`lista[N]{c1,c2}:` seguido de N linhas é uma tabela com essas colunas; `- ` marca itens; strings entre aspas quando ambíguas.",
        "csv" => "Resultados tabulares podem vir em CSV: a primeira linha traz metadados, a segunda os nomes de coluna com caminhos pontuados.",
        "tsv" => "Resultados tabulares podem vir em TSV: a primeira linha traz metadados, a segunda os nomes de coluna com caminhos pontuados.",
        "markdown" => "Resultados tabulares podem vir como tabela Markdown, com caminhos pontuados nas colunas.",
        "yaml" => "Resultados de ferramentas podem vir em YAML.",
        _ => "",
    };

    // ---------------------------------------------------------------- payloads

    private static readonly JsonWriterSettings CanonicalSettings = new() { OutputMode = JsonOutputMode.CanonicalExtendedJson };
    private static readonly JsonWriterSettings RelaxedSettings = new() { OutputMode = JsonOutputMode.RelaxedExtendedJson };

    internal static Payload Build(Scenario scenario, DataModel model)
    {
        if (scenario.Documents is null)
        {
            var tree = scenario.Metadata!.DeepClone().AsObject();
            var records = tree.Select(static entry => entry.Value).OfType<JsonArray>().FirstOrDefault();
            return new()
            {
                Scenario = scenario, Model = model, Tree = tree, Records = records is not null && records.All(static item => item is JsonObject)
                    ? records : null,
                Flags = FlagsOf(tree),
            };
        }
        var settings = model == DataModel.Canonical ? CanonicalSettings : RelaxedSettings;
        var strings = scenario.Documents.Select(document => document.ToJson(settings)).ToList();
        var results = new JsonArray([.. strings.Select(static text => JsonNode.Parse(text))]);
        var payload = new JsonObject
        {
            ["available"] = true, ["executionId"] = "7d1b9a52-6a0c-4c55-9f1e-0d6f0bb9b1a4", ["tabId"] = "tab-1", ["resultIndex"] = 0,
            ["resultSetCount"] = 1, ["results"] = results, ["hasMore"] = false, ["truncated"] = false, ["sourceTruncated"] = false,
        };
        return new() { Scenario = scenario, Model = model, Tree = payload, Records = results, Flags = FlagsOf(payload), DocumentStrings = strings };
    }

    private static string FlagsOf(JsonObject tree) =>
        string.Join(' ', tree.Where(static entry => entry.Value is JsonValue).Select(static entry => $"{entry.Key}={entry.Value!.ToJsonString(Compact)}"));

    // Exactly what the local agent receives today: snapshot JSON (Web options, documents as EJSON strings) wrapped
    // again as a string by LocalAgentPromptBuilder.BuildToolResponse (default serializer options).
    private static string? V1Local(Payload payload)
    {
        string data;
        if (payload.DocumentStrings is { } documents)
        {
            if (payload.Model != DataModel.Canonical) return null; // the Studio captures canonical EJSON only
            data = JsonSerializer.Serialize(new
            {
                available = true, executionId = "7d1b9a52-6a0c-4c55-9f1e-0d6f0bb9b1a4", tabId = "tab-1", resultIndex = 0, resultSetCount = 1,
                results = documents, hasMore = false, truncated = false, sourceTruncated = false,
            }, Web);
        }
        else data = payload.Tree.ToJsonString(Web);
        return JsonSerializer.Serialize(new { status = "Succeeded", result = data, error = (string?)null, truncated = false });
    }

    // ---------------------------------------------------------------- delimited (CSV, TSV) and Markdown

    private static List<(string Path, JsonNode? Value)>? Flatten(JsonObject obj)
    {
        var cells = new List<(string, JsonNode?)>();
        return Walk(obj, "") ? cells : null;

        bool Walk(JsonObject current, string prefix)
        {
            foreach (var (key, value) in current)
            {
                if (key.Contains('.', StringComparison.Ordinal)) return false; // dotted key: ambiguous path
                var path = prefix + key;
                switch (value)
                {
                    case JsonArray: return false; // arrays have no lossless cell form
                    case JsonObject { Count: 0 }: return false;
                    case JsonObject child: if (!Walk(child, path + ".")) return false; break;
                    default: cells.Add((path, value)); break;
                }
            }
            return true;
        }
    }

    private static (List<string> Columns, List<Dictionary<string, JsonNode?>> Rows)? Table(Payload payload)
    {
        if (payload.Records is not { Count: > 0 } records) return null;
        var columns = new List<string>();
        var rows = new List<Dictionary<string, JsonNode?>>();
        foreach (var record in records)
        {
            if (Flatten(record!.AsObject()) is not { } cells) return null;
            var row = new Dictionary<string, JsonNode?>(StringComparer.Ordinal);
            foreach (var (path, value) in cells)
            {
                if (!columns.Contains(path)) columns.Add(path);
                row[path] = value;
            }
            rows.Add(row);
        }
        return (columns, rows);
    }

    private static string Scalar(JsonNode? value) => value switch
    {
        null => "",
        _ when value.GetValueKind() == JsonValueKind.String => value.GetValue<string>(),
        _ => value.ToJsonString(Compact),
    };

    private static string? Delimited(Payload payload, char delimiter)
    {
        if (Table(payload) is not { } table) return null;
        var builder = new StringBuilder(payload.Flags).Append('\n');
        builder.AppendJoin(delimiter, table.Columns.Select(column => Cell(column, delimiter))).Append('\n');
        foreach (var row in table.Rows)
            builder.AppendJoin(delimiter, table.Columns.Select(column => Cell(row.TryGetValue(column, out var value) ? Scalar(value) : "", delimiter)))
                .Append('\n');
        return builder.ToString().TrimEnd('\n');
    }

    private static string Cell(string text, char delimiter)
    {
        if (delimiter == '\t')
            return text.Replace("\\", "\\\\", StringComparison.Ordinal).Replace("\t", "\\t", StringComparison.Ordinal)
                .Replace("\n", "\\n", StringComparison.Ordinal).Replace("\r", "\\r", StringComparison.Ordinal);
        return text.IndexOfAny([',', '"', '\n', '\r']) >= 0 || text.Trim() != text
            ? "\"" + text.Replace("\"", "\"\"", StringComparison.Ordinal) + "\""
            : text;
    }

    [GeneratedRegex("^-?(?:0|[1-9][0-9]*)(?:\\.[0-9]+)?(?:[eE][+-]?[0-9]+)?$")]
    private static partial Regex JsonNumber();

    // Cells carry no type: "true"/"false" and numeric text become booleans/numbers, empty cells become absent fields.
    // This is the loss the study measures, not a bug.
    private static JsonNode? DecodeDelimited(string text, Payload payload, char delimiter)
    {
        var rows = delimiter == ','
            ? ParseCsv(text)
            : [.. text.Split('\n').Select(static line => line.Split('\t').Select(UnescapeTsv).ToList())];
        var columns = rows[1];
        var records = new JsonArray();
        foreach (var row in rows.Skip(2))
        {
            var record = new JsonObject();
            for (var index = 0; index < columns.Count; index++)
            {
                var cell = row[index];
                if (cell.Length == 0) continue;
                JsonNode? value = cell is "true" or "false" ? JsonValue.Create(cell == "true")
                    : JsonNumber().IsMatch(cell) ? JsonNode.Parse(cell) : JsonValue.Create(cell);
                var target = record;
                var parts = columns[index].Split('.');
                foreach (var part in parts[..^1])
                {
                    if (target[part] is not JsonObject child) target[part] = child = new JsonObject();
                    target = child;
                }
                target[parts[^1]] = value;
            }
            records.Add(record);
        }
        // Rebuild the tool payload: flags are restored from the original (the header line is informational only).
        var tree = payload.Tree.DeepClone().AsObject();
        var key = tree.First(static entry => entry.Value is JsonArray).Key;
        tree[key] = records;
        return tree;
    }

    private static string UnescapeTsv(string cell)
    {
        var builder = new StringBuilder();
        for (var index = 0; index < cell.Length; index++)
        {
            if (cell[index] != '\\' || index + 1 == cell.Length) { builder.Append(cell[index]); continue; }
            builder.Append(cell[++index] switch { 't' => '\t', 'n' => '\n', 'r' => '\r', var other => other });
        }
        return builder.ToString();
    }

    private static List<List<string>> ParseCsv(string text)
    {
        var rows = new List<List<string>>();
        var row = new List<string>();
        var cell = new StringBuilder();
        var quoted = false;
        for (var index = 0; index < text.Length; index++)
        {
            var character = text[index];
            if (quoted)
            {
                if (character == '"' && index + 1 < text.Length && text[index + 1] == '"') { cell.Append('"'); index++; }
                else if (character == '"') quoted = false;
                else cell.Append(character);
            }
            else if (character == '"') quoted = true;
            else if (character == ',') { row.Add(cell.ToString()); cell.Clear(); }
            else if (character == '\n') { row.Add(cell.ToString()); cell.Clear(); rows.Add(row); row = []; }
            else cell.Append(character);
        }
        row.Add(cell.ToString());
        rows.Add(row);
        return rows;
    }

    private static string? Markdown(Payload payload)
    {
        if (Table(payload) is not { } table) return null;
        static string Escape(string text) => text.Replace("|", "\\|", StringComparison.Ordinal).Replace("\n", "<br>", StringComparison.Ordinal);
        var builder = new StringBuilder(payload.Flags).Append("\n\n| ").AppendJoin(" | ", table.Columns.Select(Escape)).Append(" |\n|");
        builder.Append(string.Concat(Enumerable.Repeat("---|", table.Columns.Count))).Append('\n');
        foreach (var row in table.Rows)
            builder.Append("| ").AppendJoin(" | ", table.Columns.Select(column => Escape(row.TryGetValue(column, out var value) ? Scalar(value) : "")))
                .Append(" |\n");
        return builder.ToString().TrimEnd('\n');
    }

    // ---------------------------------------------------------------- YAML (emitter only, YAML 1.2 core schema)

    [GeneratedRegex("^[A-Za-z_][A-Za-z0-9_.]*$")]
    private static partial Regex PlainKey();

    [GeneratedRegex("^[\\p{L}_][^:#\\n\\r\\t\"'{}\\[\\],&*!|>%@`]*$")]
    private static partial Regex PlainScalar();

    private static readonly HashSet<string> Reserved = new(StringComparer.OrdinalIgnoreCase)
        { "true", "false", "null", "yes", "no", "on", "off", "y", "n", "~" };

    private static string Yaml(JsonNode tree)
    {
        var lines = new List<string>();
        Emit(tree, 0, lines);
        return string.Join('\n', lines);
    }

    private static string YamlKey(string key) => PlainKey().IsMatch(key) ? key : JsonSerializer.Serialize(key, Compact);

    private static string YamlScalar(JsonNode? value)
    {
        if (value is null) return "null";
        if (value.GetValueKind() != JsonValueKind.String) return value.ToJsonString(Compact);
        var text = value.GetValue<string>();
        return PlainScalar().IsMatch(text) && text.Trim() == text && !Reserved.Contains(text) && !JsonNumber().IsMatch(text)
            ? text : JsonSerializer.Serialize(text, Compact);
    }

    private static void Emit(JsonNode? node, int indent, List<string> lines)
    {
        var pad = new string(' ', indent);
        if (node is JsonObject obj)
        {
            foreach (var (key, value) in obj)
            {
                switch (value)
                {
                    case JsonObject { Count: 0 }: lines.Add($"{pad}{YamlKey(key)}: {{}}"); break;
                    case JsonArray { Count: 0 }: lines.Add($"{pad}{YamlKey(key)}: []"); break;
                    case JsonObject or JsonArray: lines.Add($"{pad}{YamlKey(key)}:"); Emit(value, indent + 2, lines); break;
                    default: lines.Add($"{pad}{YamlKey(key)}: {YamlScalar(value)}"); break;
                }
            }
        }
        else if (node is JsonArray array)
        {
            foreach (var item in array)
            {
                if (item is JsonObject { Count: > 0 } child)
                {
                    var nested = new List<string>();
                    Emit(child, indent + 2, nested);
                    lines.Add(pad + "- " + nested[0][(indent + 2)..]);
                    lines.AddRange(nested.Skip(1));
                }
                else if (item is JsonArray { Count: > 0 } inner)
                {
                    lines.Add(pad + "-");
                    Emit(inner, indent + 2, lines);
                }
                else lines.Add(pad + "- " + (item is JsonObject ? "{}" : item is JsonArray ? "[]" : YamlScalar(item)));
            }
        }
        else lines.Add(pad + YamlScalar(node));
    }

    internal static string Invariant(double value) => value.ToString("0.##", CultureInfo.InvariantCulture);
}
