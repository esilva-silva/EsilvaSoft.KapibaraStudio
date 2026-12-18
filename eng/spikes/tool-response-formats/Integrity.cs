using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using MongoDB.Bson;

namespace ToolResponseFormatSpike;

/// <summary>Round-trip checks. Numbers keep their lexical class: 1 (integer) and 1.0 (double) are different values.</summary>
internal static class Integrity
{
    internal const string Exact = "exata";
    internal const string NotMeasured = "não medida";

    /// <summary>Compares the decoded tree with the source tree and, for records, the decoded documents with the BSON.</summary>
    internal static string Check(Payload payload, JsonNode? decoded)
    {
        if (Difference(payload.Tree, decoded, "$") is { } difference) return "perda: " + difference;
        if (payload.Scenario.Documents is not { } documents || payload.Model == DataModel.None) return Exact;
        var results = decoded!["results"]!.AsArray();
        for (var index = 0; index < documents.Count; index++)
        {
            var parsed = BsonDocument.Parse(results[index]!.ToJsonString());
            if (StrictBsonDifference(documents[index], parsed, "$") is { } bsonDifference) return "perda BSON: " + bsonDifference;
        }
        return Exact;
    }

    /// <summary>What the data model itself loses before any format: relaxed EJSON parsed back vs the original BSON.</summary>
    internal static string ModelLoss(Payload payload)
    {
        if (payload.Scenario.Documents is not { } documents || payload.DocumentStrings is not { } strings) return "n/a";
        for (var index = 0; index < documents.Count; index++)
        {
            var parsed = BsonDocument.Parse(strings[index]);
            if (StrictBsonDifference(documents[index], parsed, "$") is { } difference) return difference;
        }
        return "nenhuma";
    }

    // BsonValue.Equals treats Int32(5) and Int64(5) as equal; the study needs the BSON type preserved too.
    private static string? StrictBsonDifference(BsonValue expected, BsonValue actual, string path)
    {
        if (expected.BsonType != actual.BsonType) return $"{path}: {expected.BsonType} → {actual.BsonType}";
        switch (expected)
        {
            case BsonDocument document:
                var other = actual.AsBsonDocument;
                foreach (var element in document)
                {
                    if (!other.TryGetValue(element.Name, out var value)) return $"{path}.{element.Name} ausente";
                    if (StrictBsonDifference(element.Value, value, $"{path}.{element.Name}") is { } inner) return inner;
                }
                return other.ElementCount == document.ElementCount ? null : $"{path}: campos extras";
            case BsonArray array:
                var list = actual.AsBsonArray;
                if (list.Count != array.Count) return $"{path}: tamanho do array";
                for (var index = 0; index < array.Count; index++)
                    if (StrictBsonDifference(array[index], list[index], $"{path}[{index}]") is { } inner) return inner;
                return null;
            default:
                return expected.Equals(actual) ? null : $"{path}: valor alterado";
        }
    }


    private static string? Difference(JsonNode? expected, JsonNode? actual, string path)
    {
        switch (expected)
        {
            case null:
                return actual is null ? null : $"{path}: null → {actual.ToJsonString()}";
            case JsonObject obj:
                if (actual is not JsonObject other) return $"{path}: objeto → {Describe(actual)}";
                foreach (var (key, child) in obj)
                {
                    if (!other.ContainsKey(key)) return $"{path}.{key} ausente";
                    if (Difference(child, other[key], $"{path}.{key}") is { } inner) return inner;
                }
                return other.Count == obj.Count ? null : $"{path}: campos extras";
            case JsonArray array:
                if (actual is not JsonArray list || list.Count != array.Count) return $"{path}: array → {Describe(actual)}";
                for (var index = 0; index < array.Count; index++)
                    if (Difference(array[index], list[index], $"{path}[{index}]") is { } inner) return inner;
                return null;
            default:
                if (actual is not JsonValue value) return $"{path}: valor → {Describe(actual)}";
                var expectedKind = expected.GetValueKind();
                if (expectedKind != value.GetValueKind()) return $"{path}: {expectedKind} → {value.GetValueKind()}";
                if (expectedKind != JsonValueKind.Number) return JsonNode.DeepEquals(expected, actual) ? null : $"{path}: valor alterado";
                var left = expected.ToJsonString();
                var right = actual.ToJsonString();
                if (IsInteger(left) != IsInteger(right)) return $"{path}: {left} → {right} (inteiro/double)";
                // Integers compare exactly (beyond 2^53 too); non-integers compare as the IEEE double they denote,
                // so 78.890000000000001 and 78.89 are the same value.
                var same = IsInteger(left)
                    ? decimal.TryParse(left, NumberStyles.Float, CultureInfo.InvariantCulture, out var leftDecimal) &&
                      decimal.TryParse(right, NumberStyles.Float, CultureInfo.InvariantCulture, out var rightDecimal) && leftDecimal == rightDecimal
                    : double.Parse(left, CultureInfo.InvariantCulture).Equals(double.Parse(right, CultureInfo.InvariantCulture));
                return same ? null : $"{path}: {left} → {right}";
        }
    }

    private static bool IsInteger(string number) => !number.Contains('.') && !number.Contains('e') && !number.Contains('E');

    private static string Describe(JsonNode? node) => node switch
    {
        null => "ausente/null",
        JsonObject => "objeto",
        JsonArray array => $"array[{array.Count}]",
        _ => node.GetValueKind().ToString(),
    };
}
