using System.Text.Json.Nodes;

namespace ToolResponseFormatSpike;

/// <summary>One textual representation. <c>Decode</c> is null when the study has no decoder for it.</summary>
internal sealed record Format(string Name, Func<Payload, string?> Encode, Func<string, Payload, JsonNode?>? Decode);
