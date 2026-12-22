using System.Text.Json.Nodes;
using MongoDB.Bson;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;

internal sealed record ToolFormatDatasetVisible(bool Available, bool Cut, string? ErrorCode, IReadOnlyList<BsonDocument> Documents, JsonObject? Next = null,
    JsonObject? Data = null)
{
    public int Count => Documents.Count;

    public string Partial(string sentence) =>
        Cut ? $"Entre os {Count} documentos que vieram (a resposta foi cortada), {char.ToLowerInvariant(sentence[0])}{sentence[1..]}" : sentence;
}
