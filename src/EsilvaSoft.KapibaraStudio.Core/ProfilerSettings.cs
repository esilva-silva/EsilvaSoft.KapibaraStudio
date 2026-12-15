using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace EsilvaSoft.KapibaraStudio.Core;

public sealed record ProfilerSettings(int Level, int? SlowMs, decimal? SampleRate, string? FilterDigest)
{
    public static ProfilerSettings Parse(string json)
    {
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;
        if (root.ValueKind != JsonValueKind.Object || !TryReadInt(root, "was", out var level)
            || level is < 0 or > 2)
            throw new ArgumentException("A resposta do profiler não contém um nível válido.", nameof(json));
        int? slow = TryReadInt(root, "slowms", out var slowValue) ? slowValue : null;
        decimal? rate = TryReadDecimal(root, "sampleRate", out var rateValue) ? rateValue : null;
        var filter = root.TryGetProperty("filter", out var filterValue)
            && filterValue.ValueKind is not (JsonValueKind.Null or JsonValueKind.Undefined)
            ? Digest(filterValue.GetRawText()) : null;
        return new ProfilerSettings(level, slow, rate, filter);
    }

    public static bool IsMongos(string helloJson)
    {
        using var document = JsonDocument.Parse(helloJson);
        var root = document.RootElement;
        if (root.ValueKind != JsonValueKind.Object)
            throw new ArgumentException("A resposta de topologia não é válida.", nameof(helloJson));
        return root.TryGetProperty("msg", out var message)
            && message.ValueKind == JsonValueKind.String
            && string.Equals(message.GetString(), "isdbgrid", StringComparison.Ordinal);
    }

    public static string DigestFilter(string filterJson)
    {
        using var document = JsonDocument.Parse(filterJson);
        return Digest(document.RootElement.GetRawText());
    }

    private static string Digest(string text) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)));

    private static bool TryReadInt(JsonElement root, string property, out int value)
    {
        value = 0;
        if (!root.TryGetProperty(property, out var element))
            return false;
        if (element.ValueKind == JsonValueKind.Object
            && (element.TryGetProperty("$numberInt", out var wrapped)
                || element.TryGetProperty("$numberLong", out wrapped)))
            element = wrapped;
        return element.ValueKind == JsonValueKind.Number && element.TryGetInt32(out value)
            || element.ValueKind == JsonValueKind.String
                && int.TryParse(element.GetString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out value);
    }

    private static bool TryReadDecimal(JsonElement root, string property, out decimal value)
    {
        value = 0;
        if (!root.TryGetProperty(property, out var element))
            return false;
        if (element.ValueKind == JsonValueKind.Object
            && (element.TryGetProperty("$numberDouble", out var wrapped)
                || element.TryGetProperty("$numberDecimal", out wrapped)
                || element.TryGetProperty("$numberInt", out wrapped)))
            element = wrapped;
        return element.ValueKind == JsonValueKind.Number && element.TryGetDecimal(out value)
            || element.ValueKind == JsonValueKind.String
                && decimal.TryParse(element.GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out value);
    }
}
