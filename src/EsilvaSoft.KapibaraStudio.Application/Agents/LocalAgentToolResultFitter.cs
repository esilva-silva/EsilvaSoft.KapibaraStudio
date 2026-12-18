using System.Text;
using System.Text.Json;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;

/// <summary>
/// Fits a JSON tool result into the local model's per-result byte budget without splitting JSON.
/// </summary>
/// <remarks>
/// The tools build their output for the 256 KiB channel limit, while a local profile accepts only a few KiB per result.
/// A result that fits is returned unchanged, byte for byte, so the trained prompt is preserved. Otherwise whole trailing
/// items of the top-level arrays are dropped (an Extended JSON document is never split) and the diagnostic text fields
/// are cut at a rune boundary; the result's own <c>truncated</c> flag, and <c>hasMore</c> when present, report the cut.
/// </remarks>
internal static class LocalAgentToolResultFitter
{
    internal const string ResultTooLargeCode = "ResultTooLarge";

    // Free text already sanitized and capped by get_query_diagnostics; identifiers are never cut.
    private static readonly string[] TextProperties = ["messages", "errors"];

    internal enum Outcome
    {
        /// <summary>The data fits the budget and is returned unchanged.</summary>
        Unchanged,
        /// <summary>Whole items or diagnostic text were removed; the JSON stays valid and flags the cut.</summary>
        Reduced,
        /// <summary>The data is a JSON object that cannot be reduced into the budget without misleading the model.</summary>
        TooLarge,
        /// <summary>The data is not a JSON object; the caller bounds it as plain text.</summary>
        NotJsonObject,
    }

    internal static Outcome Fit(string data, int maximumBytes, out string fitted)
    {
        fitted = data;
        if (Encoding.UTF8.GetByteCount(data) <= maximumBytes) return Outcome.Unchanged;
        if (data.Length == 0 || data[0] != '{') return Outcome.NotJsonObject;
        try
        {
            using var document = JsonDocument.Parse(data);
            if (document.RootElement.ValueKind != JsonValueKind.Object) return Outcome.NotJsonObject;
            return FitObject(document.RootElement, maximumBytes, out fitted);
        }
        catch (JsonException)
        {
            return Outcome.NotJsonObject;
        }
    }

    private static Outcome FitObject(JsonElement root, int maximumBytes, out string fitted)
    {
        fitted = "";
        var members = root.EnumerateObject().Select(static property => new Member(property)).ToArray();
        // Without its own truncation flag a result cannot say that it was cut: reject instead of hiding data.
        if (!members.Any(static member => member.Name == "truncated" && member.Value.ValueKind is JsonValueKind.True or JsonValueKind.False))
            return Outcome.TooLarge;

        foreach (var member in members)
        {
            member.Kept = 0;
            member.Text = member.IsText ? "" : null;
        }
        if (Size(members) > maximumBytes) return Outcome.TooLarge;

        // Arrays first, in property order: keep the longest prefix of whole items that fits.
        foreach (var member in members.Where(static member => member.Items is not null))
        {
            var used = Size(members);
            foreach (var item in member.Items!)
            {
                var extra = Encoding.UTF8.GetByteCount(item) + (member.Kept > 0 ? 1 : 0);
                if (used + extra > maximumBytes) break;
                used += extra;
                member.Kept++;
            }
            // An empty list would read as "nothing exists" and an empty page invites the same call again.
            if (member.Kept == 0 && member.Items!.Length > 0) return Outcome.TooLarge;
        }

        // Then diagnostic text, cut at a rune boundary with the encoder that produced it.
        foreach (var member in members.Where(static member => member.IsText))
        {
            var runes = member.Value.GetString()!.EnumerateRunes().ToArray();
            int low = 0, high = runes.Length;
            while (low < high)
            {
                var middle = (low + high + 1) / 2;
                member.Text = Prefix(runes, middle);
                if (Size(members) <= maximumBytes) low = middle;
                else high = middle - 1;
            }
            member.Text = Prefix(runes, low);
        }

        fitted = Compose(members);
        return Encoding.UTF8.GetByteCount(fitted) <= maximumBytes ? Outcome.Reduced : Outcome.TooLarge;
    }

    private static string Prefix(Rune[] runes, int count)
    {
        var text = new StringBuilder();
        for (var index = 0; index < count; index++) text.Append(runes[index].ToString());
        return text.ToString();
    }

    private static int Size(Member[] members) => Encoding.UTF8.GetByteCount(Compose(members));

    private static string Compose(Member[] members)
    {
        var droppedItems = members.Any(static member => member.Items is not null && member.Kept < member.Items.Length);
        var json = new StringBuilder("{");
        foreach (var member in members)
        {
            if (json.Length > 1) json.Append(',');
            json.Append(JsonSerializer.Serialize(member.Name, AgentToolValidation.SerializerOptions)).Append(':');
            if (member.Name == "truncated" && member.Value.ValueKind is JsonValueKind.True or JsonValueKind.False)
                json.Append("true");
            else if (member.Name == "hasMore" && member.Value.ValueKind is JsonValueKind.True or JsonValueKind.False)
                json.Append(droppedItems || member.Value.GetBoolean() ? "true" : "false");
            else if (member.Items is not null)
                json.Append('[').AppendJoin(',', member.Items.Take(member.Kept)).Append(']');
            else if (member.Text is not null)
                json.Append(JsonSerializer.Serialize(member.Text, AgentToolValidation.SerializerOptions));
            else
                json.Append(member.Value.GetRawText());
        }
        return json.Append('}').ToString();
    }

    private sealed class Member(JsonProperty property)
    {
        public string Name { get; } = property.Name;
        public JsonElement Value { get; } = property.Value;

        /// <summary>Raw text of each item of a top-level array, or <see langword="null"/>.</summary>
        public string[]? Items { get; } = property.Value.ValueKind == JsonValueKind.Array
            ? property.Value.EnumerateArray().Select(static item => item.GetRawText()).ToArray()
            : null;

        public bool IsText { get; } = property.Value.ValueKind == JsonValueKind.String &&
            TextProperties.Contains(property.Name, StringComparer.Ordinal);

        public int Kept { get; set; }
        public string? Text { get; set; }
    }
}
