using MongoDB.Bson;
using MongoDB.Bson.IO;

namespace EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

internal static class DocumentSnapshotFilter
{
    private static readonly JsonWriterSettings CanonicalJson = new() { OutputMode = JsonOutputMode.CanonicalExtendedJson };

    public static string Create(string identityFilter, string snapshotJson)
    {
        var snapshot = BsonDocument.Parse(snapshotJson);
        var expectedTypes = new BsonArray();
        CollectTypes(snapshot, [], expectedTypes);
        var valueMatch = new BsonDocument("$eq", new BsonArray { "$$ROOT", new BsonDocument("$literal", snapshot) });
        var match = expectedTypes.Count == 0
            ? valueMatch
            : new BsonDocument("$cond", new BsonArray { valueMatch, CreateTypeMatch(expectedTypes), false });
        var filter = new BsonDocument("$and", new BsonArray
        {
            BsonDocument.Parse(identityFilter),
            new BsonDocument("$expr", match)
        });
        return filter.ToJson(CanonicalJson);
    }

    private static void CollectTypes(BsonValue value, List<int> path, BsonArray expectedTypes)
    {
        switch (value)
        {
            case BsonDocument document:
                for (var index = 0; index < document.ElementCount; index++)
                {
                    // Negative positions identify document fields; non-negative positions identify array elements.
                    path.Add(-index - 1);
                    CollectTypes(document.GetElement(index).Value, path, expectedTypes);
                    path.RemoveAt(path.Count - 1);
                }
                return;
            case BsonArray array:
                for (var index = 0; index < array.Count; index++)
                {
                    path.Add(index);
                    CollectTypes(array[index], path, expectedTypes);
                    path.RemoveAt(path.Count - 1);
                }
                return;
        }

        var type = value.BsonType switch
        {
            BsonType.Int32 => "int",
            BsonType.Int64 => "long",
            BsonType.Double => "double",
            BsonType.Decimal128 => "decimal",
            BsonType.String => "string",
            BsonType.Symbol => "symbol",
            _ => null
        };
        if (type is not null)
            expectedTypes.Add(new BsonDocument { ["path"] = new BsonArray(path), ["type"] = type });
    }

    private static BsonDocument CreateTypeMatch(BsonArray expectedTypes)
    {
        // MongoDB value equality groups numeric types and groups Symbol with String. Once the values and shape
        // match, walk each recorded path by position so field names with dots or dollar signs stay literal.
        var typeMatch = BsonDocument.Parse("""
            {
              "$allElementsTrue": [{
                "$map": {
                  "input": [],
                  "as": "expected",
                  "in": { "$eq": [
                    { "$type": { "$reduce": {
                      "input": "$$expected.path",
                      "initialValue": "$$ROOT",
                      "in": { "$cond": [
                        { "$lt": ["$$this", 0] },
                        { "$let": {
                          "vars": { "field": { "$arrayElemAt": [
                            { "$objectToArray": "$$value" },
                            { "$subtract": [-1, "$$this"] }
                          ] } },
                          "in": "$$field.v"
                        } },
                        { "$arrayElemAt": ["$$value", "$$this"] }
                      ] }
                    } } },
                    "$$expected.type"
                  ] }
                }
              }]
            }
            """);
        typeMatch["$allElementsTrue"][0]["$map"]["input"] = new BsonDocument("$literal", expectedTypes);
        return typeMatch;
    }
}
