using System.Text.Json.Nodes;

namespace ToolResponseFormatSpike;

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
