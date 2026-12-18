using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;

/// <summary>Format chosen for one v2 tool response.</summary>
public enum LocalAgentToolResultFormat { Json, Toon }

/// <summary>Inputs of a v2 tool response: byte ceiling, whether the profile accepts TOON and the user's preference.</summary>
public sealed record LocalAgentToolResponseOptions(int MaximumBytes, bool AllowsToon, AgentToolResultFormat Preference)
{
    /// <summary>Smallest tabular array that makes TOON worth it in Automatic (study of 17/12/2026: break-even of 2–3 rows).</summary>
    public int ToonMinimumRows { get; init; } = 3;
}

/// <summary>
/// One rendered v2 tool message plus what the diagnostics may record about it (never its content).
/// <see cref="Reason"/> is one of: <c>error</c>, <c>user-json</c>, <c>not-allowed</c>, <c>not-tabular</c>,
/// <c>below-threshold</c>, <c>no-savings</c>, <c>selected</c>, <c>user-toon</c>, <c>too-large</c> or <c>fallback:&lt;type&gt;</c>.
/// </summary>
public sealed record LocalAgentToolResponse(string Text, LocalAgentToolResultFormat Format, string Reason, bool Cut, int JsonBytes)
{
    public int Bytes => Encoding.UTF8.GetByteCount(Text);

    /// <summary>The message as a JSON tree, whatever the text format; set when the tool succeeded with object data (KapiLab datasets).</summary>
    internal JsonObject? Message { get; init; }
}

/// <summary>
/// Tool messages of the <c>local-agent-qwen3-v2</c> contract (see <c>docs/MVP/contratos/tools-agentes-v2.md</c>):
/// control fields first (<c>ok</c>, <c>cut</c>, <c>next</c>), then <c>data</c> or <c>error</c>; compact JSON by default and
/// TOON only for tabular data on profiles that accept it. Captured documents (canonical Extended JSON strings) become
/// objects, so the model never reads nested escapes. No output contains <c>&lt;</c> or <c>&gt;</c>: the tokenizer
/// would turn data such as <c>&lt;|im_end|&gt;</c> or <c>&lt;/tool_response&gt;</c> into control tokens.
/// </summary>
public static class LocalAgentToolResponseV2
{
    private static readonly JsonSerializerOptions Compact = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping, MaxDepth = 256 };

    /// <summary>Error details dropped in this order when an error message does not fit; the code always stays.</summary>
    private static readonly string[] DroppableErrorFields = ["candidates", "expected", "field", "hint"];

    /// <summary>Top-level properties whose items are documents serialized as canonical Extended JSON strings.</summary>
    private static readonly Dictionary<string, string> EmbeddedDocuments = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        [AgentProductToolNames.GetQueryResults] = "results",
    };

    public static LocalAgentToolResponse Build(string toolName, AgentToolResult result, LocalAgentToolResponseOptions options) =>
        Build(toolName, null, result, options);

    /// <summary>
    /// The v2 message of one call. <paramref name="argumentsJson"/> (the call as the model wrote it) gives <c>next</c> its
    /// ready-made arguments and lets a failure point at the argument outside the schema.
    /// </summary>
    public static LocalAgentToolResponse Build(string toolName, string? argumentsJson, AgentToolResult result, LocalAgentToolResponseOptions options)
    {
        ArgumentNullException.ThrowIfNull(toolName);
        ArgumentNullException.ThrowIfNull(result);
        ArgumentNullException.ThrowIfNull(options);
        var limit = Math.Clamp(options.MaximumBytes, 1, 65_536);
        var call = new Call(toolName, argumentsJson);
        if (result.Status != AgentToolResultStatus.Succeeded) return Failure(call, result, limit);
        if (Parse(result.Data) is not { } data)
        {
            // Not a JSON object: the text goes as a string, cut at a rune boundary only if it cannot fit.
            var text = result.Data ?? "";
            var plain = Json(Envelope(true, result.Truncated, JsonValue.Create(text)));
            if (Bytes(plain) <= limit) return new(plain, LocalAgentToolResultFormat.Json, "not-tabular", result.Truncated, Bytes(plain));
            var room = limit - Bytes(Json(Envelope(true, true, JsonValue.Create(""))));
            var bounded = Json(Envelope(true, true, JsonValue.Create(Prefix(text, room))));
            return Bytes(bounded) <= limit ? new(bounded, LocalAgentToolResultFormat.Json, "not-tabular", true, Bytes(plain)) : TooLarge(call, limit);
        }
        ExpandDocuments(toolName, data);
        var full = Render(call, data, result.Truncated, options);
        if (full.Bytes <= limit) return full;
        if (ReduceArrays(call, data, result.Truncated, options, limit) is { } reduced) return reduced;
        // Diagnostics text (messages/errors) and other shapes: the v1 structural fitter on the original data.
        if (LocalAgentToolResultFitter.Fit(result.Data!, limit, out var fitted) == LocalAgentToolResultFitter.Outcome.Reduced &&
            Parse(fitted) is { } fittedData)
        {
            ExpandDocuments(toolName, fittedData);
            var rendered = Render(call, fittedData, true, options);
            if (rendered.Bytes <= limit) return rendered;
        }
        return TooLarge(call, limit);
    }

    /// <summary>
    /// The message of a <c>kapibara-tools-v2</c> call the session composed over v1 reads (<see cref="LocalAgentToolV2Run"/>).
    /// The tool built its data for the budget and decided its own <c>next</c>; errors take the v2 hints and the candidates
    /// it found. If the message still does not fit, arrays are reduced as for any tool and <c>next</c> is dropped.
    /// </summary>
    internal static LocalAgentToolResponse BuildComposed(string toolName, string? argumentsJson, LocalAgentToolV2Outcome outcome,
        LocalAgentToolResponseOptions options)
    {
        ArgumentNullException.ThrowIfNull(toolName);
        ArgumentNullException.ThrowIfNull(outcome);
        ArgumentNullException.ThrowIfNull(options);
        var limit = Math.Clamp(options.MaximumBytes, 1, 65_536);
        var call = new Call(toolName, argumentsJson) { Composed = true, ComposedNext = outcome.Next };
        if (outcome.ErrorCode is { } code || outcome.Data is null)
        {
            var envelope = Envelope(false, outcome.Cut, null);
            envelope["error"] = LocalAgentToolGuidance.Error(toolName, outcome.ErrorCode ?? "ExecutionFailed", outcome.Hint, argumentsJson,
                catalogV2: true, outcome.Candidates);
            var full = Json(envelope);
            return Fitted(envelope, limit) is { } text
                ? new(text, LocalAgentToolResultFormat.Json, "error", outcome.Cut, Bytes(full))
                : TooLarge(call, limit);
        }
        var data = outcome.Data.DeepClone().AsObject();
        var rendered = Render(call, data, outcome.Cut, options);
        if (rendered.Bytes <= limit) return rendered;
        return ReduceArrays(call with { ComposedNext = null }, data, outcome.Cut, options, limit) ?? TooLarge(call, limit);
    }

    /// <summary>
    /// Message for a call to a name that exists nowhere in the catalog (one correction per turn, decided by the session):
    /// <c>UnknownTool</c> with the closest tools of the turn plan. Never dispatched, so nothing else is said about the name.
    /// </summary>
    public static string UnknownTool(string requestedName, IEnumerable<string> planTools, int maximumBytes)
    {
        ArgumentNullException.ThrowIfNull(requestedName);
        ArgumentNullException.ThrowIfNull(planTools);
        var envelope = Envelope(false, false, null);
        envelope["error"] = LocalAgentToolGuidance.UnknownTool(requestedName, planTools);
        return Fitted(envelope, Math.Clamp(maximumBytes, 1, 65_536)) ?? "{\"ok\":false}";
    }

    /// <summary>
    /// The answer to a step whose tool call could not be read: the error, a hint and, in <c>expected</c>, a minimal valid call
    /// of a tool the turn announced (<paramref name="toolsJson"/>), so the model can correct the envelope in one step. The
    /// example is a call body, never the tags themselves: a tool message must not form a chat control token.
    /// </summary>
    public static string InvalidToolCall(string? toolsJson, int maximumBytes)
    {
        var envelope = Envelope(false, false, null);
        var error = new JsonObject { ["code"] = "InvalidToolCallFormat" };
        if (Example(toolsJson) is { } example)
        {
            error["hint"] = "Para chamar uma ferramenta, escreva um único bloco tool_call com o JSON {\"name\",\"arguments\"}, " +
                "como em expected, e nada depois dele. Para responder, escreva só o texto.";
            error["expected"] = example;
        }
        else error["hint"] = "Não há ferramentas neste passo. Responda só com texto.";
        envelope["error"] = error;
        return Fitted(envelope, Math.Clamp(maximumBytes, 1, 65_536)) ?? "{\"ok\":false}";
    }

    // The first announced tool that needs no argument, else the first one with each required argument as a placeholder of
    // its type. Deterministic for one catalog.
    private static JsonObject? Example(string? toolsJson)
    {
        if (Parse("{\"tools\":" + (toolsJson ?? "[]") + "}")?["tools"] is not JsonArray tools) return null;
        var functions = tools.OfType<JsonObject>().Select(static tool => tool["function"] as JsonObject ?? tool)
            .Where(static function => function["name"] is JsonValue).ToList();
        if (functions.Count == 0) return null;
        var chosen = functions.FirstOrDefault(static function => function["parameters"]?["required"] is not JsonArray { Count: > 0 })
            ?? functions[0];
        var arguments = new JsonObject();
        if (chosen["parameters"]?["required"] is JsonArray required)
            foreach (var name in required.OfType<JsonValue>().Select(static value => value.GetValue<string>()))
                arguments[name] = Placeholder(chosen["parameters"]?["properties"]?[name]?["type"]?.GetValue<string>());
        return new JsonObject { ["name"] = chosen["name"]!.GetValue<string>(), ["arguments"] = arguments };
    }

    private static JsonNode Placeholder(string? type) => type switch
    {
        "integer" or "number" => 1,
        "boolean" => true,
        "array" => new JsonArray(),
        "object" => new JsonObject(),
        _ => "...",
    };

    /// <summary>Bytes of the successful JSON message for <paramref name="data"/>: what a composed tool measures its fit with.</summary>
    internal static int MessageBytes(JsonObject data, bool cut, JsonObject? next) =>
        Bytes(Json(Envelope(true, cut, data.DeepClone(), next?.DeepClone().AsObject())));

    /// <summary>A captured document (canonical Extended JSON string) as the object the model reads; null when it is not one.</summary>
    internal static JsonObject? Document(string? ejson) => Parse(ejson);

    private sealed record Call(string ToolName, string? ArgumentsJson)
    {
        /// <summary>A v2 call composed by the session: v2 schema and hints, and the <c>next</c> the tool decided.</summary>
        public bool Composed { get; init; }

        public JsonObject? ComposedNext { get; init; }
    }

    /// <summary>True when the text cannot form a chat control token of the Qwen3 tokenizer.</summary>
    public static bool IsControlTokenSafe(string text) => !text.Contains('<') && !text.Contains('>');

    private static LocalAgentToolResponse Render(Call call, JsonObject data, bool cut, LocalAgentToolResponseOptions options)
    {
        // next is derived from what this very page shows, so a reduced page points right after its last item.
        var next = call.Composed ? call.ComposedNext?.DeepClone().AsObject() : LocalAgentToolGuidance.Next(call.ToolName, call.ArgumentsJson, data);
        var message = Envelope(true, cut, data.DeepClone(), next);
        var json = Json(message);
        var (format, reason) = Choose(data, options);
        if (format == LocalAgentToolResultFormat.Toon)
        {
            try
            {
                var toon = LocalAgentToonEncoder.Encode(message.DeepClone().AsObject());
                if (reason == "selected" && Bytes(toon) >= Bytes(json))
                    return new(json, LocalAgentToolResultFormat.Json, "no-savings", cut, Bytes(json)) { Message = message };
                if (IsControlTokenSafe(toon)) return new(toon, LocalAgentToolResultFormat.Toon, reason, cut, Bytes(json)) { Message = message };
                reason = "fallback:control-token";
            }
            catch (Exception exception) when (exception is InvalidOperationException or ArgumentException or FormatException)
            {
                reason = "fallback:" + exception.GetType().Name;
            }
        }
        return new(json, LocalAgentToolResultFormat.Json, reason, cut, Bytes(json)) { Message = message };
    }

    private static (LocalAgentToolResultFormat Format, string Reason) Choose(JsonObject data, LocalAgentToolResponseOptions options)
    {
        if (options.Preference == AgentToolResultFormat.Json) return (LocalAgentToolResultFormat.Json, "user-json");
        if (!options.AllowsToon) return (LocalAgentToolResultFormat.Json, "not-allowed");
        var rows = LargestTabularArray(data);
        if (rows == 0) return (LocalAgentToolResultFormat.Json, "not-tabular");
        if (options.Preference == AgentToolResultFormat.Toon) return (LocalAgentToolResultFormat.Toon, "user-toon");
        return rows < options.ToonMinimumRows
            ? (LocalAgentToolResultFormat.Json, "below-threshold")
            : (LocalAgentToolResultFormat.Toon, "selected");
    }

    /// <summary>
    /// Rows of the largest uniform array of objects reached through objects only; zero when there is none. A list that is not
    /// a table stays JSON even when its items hold small tables (heterogeneous documents with uniform <c>items</c>).
    /// </summary>
    internal static int LargestTabularArray(JsonNode? node) => node switch
    {
        JsonArray array when array.Count > 0 && array.All(static item => item is JsonObject { Count: > 0 }) &&
            LocalAgentToonEncoder.TabularColumns([.. array.Select(static item => item!.AsObject())]) is not null => array.Count,
        JsonArray => 0,
        JsonObject obj => obj.Select(entry => LargestTabularArray(entry.Value)).DefaultIfEmpty(0).Max(),
        _ => 0,
    };

    // Drops trailing whole items of the top-level arrays, largest first, keeping at least one item of each.
    private static LocalAgentToolResponse? ReduceArrays(Call call, JsonObject data, bool cut, LocalAgentToolResponseOptions options, int limit)
    {
        var arrays = data.Where(static entry => entry.Value is JsonArray { Count: > 1 })
            .OrderByDescending(static entry => entry.Value!.AsArray().Count).Select(static entry => entry.Key).ToList();
        var working = data.DeepClone().AsObject();
        foreach (var name in arrays)
        {
            var original = data[name]!.AsArray();
            var low = 1;
            var high = original.Count - 1;
            LocalAgentToolResponse? best = null;
            while (low <= high)
            {
                var keep = low + (high - low) / 2;
                working[name] = new JsonArray([.. original.Take(keep).Select(static item => item?.DeepClone())]);
                var rendered = Render(call, Marked(working), true, options);
                if (rendered.Bytes <= limit) { best = rendered; low = keep + 1; }
                else high = keep - 1;
            }
            if (best is not null) return best;
            working[name] = new JsonArray(original[0]?.DeepClone());
        }
        return null;
    }

    // A reduced page says so in the tool's own flags too, when the tool has them.
    private static JsonObject Marked(JsonObject data)
    {
        var marked = data.DeepClone().AsObject();
        if (marked["hasMore"] is JsonValue hasMore && hasMore.GetValueKind() is JsonValueKind.True or JsonValueKind.False)
            marked["hasMore"] = true;
        if (marked["truncated"] is JsonValue truncated && truncated.GetValueKind() is JsonValueKind.True or JsonValueKind.False)
            marked["truncated"] = true;
        return marked;
    }

    private static void ExpandDocuments(string toolName, JsonObject data)
    {
        if (!EmbeddedDocuments.TryGetValue(toolName, out var property) || data[property] is not JsonArray items) return;
        var documents = new List<JsonNode?>(items.Count);
        foreach (var item in items)
        {
            // Every item or none: a mixed array would make the model read two representations of the same field.
            if (item is not JsonValue value || value.GetValueKind() != JsonValueKind.String || Parse(value.GetValue<string>()) is not { } document)
                return;
            documents.Add(document);
        }
        data[property] = new JsonArray([.. documents]);
    }

    private static LocalAgentToolResponse Failure(Call call, AgentToolResult result, int limit)
    {
        var code = result.ErrorCode ?? result.Status.ToString();
        var envelope = Envelope(false, result.Truncated, null);
        envelope["error"] = LocalAgentToolGuidance.Error(call.ToolName, code, result.SafeMessage, call.ArgumentsJson);
        var full = Json(envelope);
        return Fitted(envelope, limit) is { } text
            ? new(text, LocalAgentToolResultFormat.Json, "error", result.Truncated, Bytes(full))
            : TooLarge(call, limit);
    }

    private static LocalAgentToolResponse TooLarge(Call call, int limit)
    {
        var envelope = Envelope(false, true, null);
        envelope["error"] = LocalAgentToolGuidance.Error(call.ToolName, LocalAgentToolResultFitter.ResultTooLargeCode, null, null,
            catalogV2: call.Composed);
        var full = Json(envelope);
        // The envelope itself is the floor; a ceiling below it still gets the code rather than an empty message.
        return new(Fitted(envelope, limit) ?? "{\"ok\":false}", LocalAgentToolResultFormat.Json, "too-large", true, Bytes(full));
    }

    // An error that does not fit loses its details first (candidates, expected, field), then the hint; never the code.
    private static string? Fitted(JsonObject envelope, int limit)
    {
        var error = envelope["error"]!.AsObject();
        foreach (var optional in DroppableErrorFields)
        {
            var text = Json(envelope);
            if (Bytes(text) <= limit) return text;
            error.Remove(optional);
        }
        var minimal = Json(envelope);
        return Bytes(minimal) <= limit ? minimal : null;
    }

    private static JsonObject Envelope(bool ok, bool cut, JsonNode? data, JsonObject? next = null)
    {
        var envelope = new JsonObject { ["ok"] = ok, ["cut"] = cut, ["next"] = next };
        if (ok) envelope["data"] = data;
        return envelope;
    }

    private static JsonObject? Parse(string? text)
    {
        if (string.IsNullOrEmpty(text)) return null;
        try { return JsonNode.Parse(text, documentOptions: new JsonDocumentOptions { MaxDepth = 128 }) as JsonObject; }
        catch (JsonException) { return null; }
    }

    // Relaxed escaping keeps accents and quotes readable; '<' and '>' can only occur inside JSON strings, where their
    // \u escapes mean the same value.
    private static string Json(JsonNode node) =>
        node.ToJsonString(Compact).Replace("<", "\\u003C", StringComparison.Ordinal).Replace(">", "\\u003E", StringComparison.Ordinal);

    private static int Bytes(string text) => Encoding.UTF8.GetByteCount(text);

    private static string Prefix(string text, int maximumBytes)
    {
        var output = new StringBuilder();
        var bytes = 0;
        foreach (var rune in text.EnumerateRunes())
        {
            // Worst case after escaping: '<'/'>' take 6 bytes, a quote or backslash 2.
            var cost = rune.Value is '<' or '>' ? 6 : rune.Value is '"' or '\\' ? 2 : rune.Value < 0x20 ? 6 : rune.Utf8SequenceLength;
            if (bytes + cost > maximumBytes) break;
            output.Append(rune.ToString());
            bytes += cost;
        }
        return output.ToString();
    }
}
