using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;

/// <summary>
/// Bounds a tool result to the bytes the agent profile allows without cutting JSON in the middle (plan B4). A JSON
/// object or array keeps its leading complete members or elements. The first member that does not fit is entered when
/// it is itself an object or array (in an array, only when it is the first element), so the result always parses and a
/// later document is never shown half cut; a scalar that does not fit is left out whole. Text that is not a JSON object
/// or array falls back to the UTF-8 cut by rune.
/// </summary>
public static class ToolResultCompactor
{
    private static readonly JsonWriterOptions Minified = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping, Indented = false };

    public static string Bound(string data, int maximumBytes, out bool truncated)
    {
        ArgumentNullException.ThrowIfNull(data);
        maximumBytes = Math.Max(1, maximumBytes);
        if (Encoding.UTF8.GetByteCount(data) <= maximumBytes)
        {
            truncated = false;
            return data;
        }
        truncated = true;
        var trimmed = data.AsSpan().TrimStart();
        if (trimmed.Length > 0 && trimmed[0] is '{' or '[')
        {
            try
            {
                using var document = JsonDocument.Parse(data);
                if (Fit(document.RootElement, maximumBytes) is { } compact) return compact;
            }
            catch (JsonException) { /* Not JSON after all: cut by rune below. */ }
        }
        return BoundedUtf8(data, maximumBytes);
    }

    /// <summary>The element itself when it fits; otherwise a valid prefix of an object or array; null when nothing fits.</summary>
    private static string? Fit(JsonElement element, int budget)
    {
        var full = Minify(element);
        if (Bytes(full) <= budget) return full;
        if (element.ValueKind is not (JsonValueKind.Object or JsonValueKind.Array) || budget < 2) return null;
        var isObject = element.ValueKind == JsonValueKind.Object;
        var output = new StringBuilder(isObject ? "{" : "[");
        var used = 2;
        var count = 0;
        IEnumerable<(string Prefix, JsonElement Value)> children = isObject
            ? element.EnumerateObject().Select(property => (MinifyName(property.Name) + ":", property.Value))
            : element.EnumerateArray().Select(item => ("", item));
        foreach (var (prefix, value) in children)
        {
            var separator = count > 0 ? 1 : 0;
            var text = prefix + Minify(value);
            var cost = separator + Bytes(text);
            if (used + cost <= budget)
            {
                if (separator > 0) output.Append(',');
                output.Append(text);
                used += cost;
                count++;
                continue;
            }
            var room = budget - used - separator - Bytes(prefix);
            // An array element is entered only when it is the first one: a later document cut in half would look whole.
            if ((isObject || count == 0) && value.ValueKind is JsonValueKind.Object or JsonValueKind.Array && Fit(value, room) is { } part)
            {
                if (separator > 0) output.Append(',');
                output.Append(prefix).Append(part);
            }
            break;
        }
        return output.Append(isObject ? '}' : ']').ToString();
    }

    private static string Minify(JsonElement element)
    {
        using var buffer = new MemoryStream();
        using (var writer = new Utf8JsonWriter(buffer, Minified)) element.WriteTo(writer);
        return Encoding.UTF8.GetString(buffer.GetBuffer(), 0, (int)buffer.Length);
    }

    private static string MinifyName(string name)
    {
        using var buffer = new MemoryStream();
        using (var writer = new Utf8JsonWriter(buffer, Minified)) writer.WriteStringValue(name);
        return Encoding.UTF8.GetString(buffer.GetBuffer(), 0, (int)buffer.Length);
    }

    private static int Bytes(string text) => Encoding.UTF8.GetByteCount(text);

    /// <summary>UTF-8 cut that never splits a rune.</summary>
    public static string BoundedUtf8(string text, int maximumBytes)
    {
        var output = new StringBuilder();
        var bytes = 0;
        foreach (var rune in text.EnumerateRunes())
        {
            var count = rune.Utf8SequenceLength;
            if (bytes + count > maximumBytes) break;
            output.Append(rune.ToString());
            bytes += count;
        }
        return output.ToString();
    }
}
