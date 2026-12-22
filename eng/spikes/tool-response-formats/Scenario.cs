using System.Text.Json.Nodes;
using MongoDB.Bson;

namespace ToolResponseFormatSpike;

/// <summary>A synthetic tool result: BSON documents (record scenarios) or a tool-metadata JSON tree.</summary>
internal sealed record Scenario(string Name, int Volume, string Kind, IReadOnlyList<BsonDocument>? Documents, JsonNode? Metadata,
    string? PlainText);
