using System.Text.Json.Nodes;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;

internal sealed record LocalAgentToolResponseCall(string ToolName, string? ArgumentsJson)
{
    /// <summary>A v2 call composed by the session: v2 schema and hints, and the <c>next</c> the tool decided.</summary>
    public bool Composed { get; init; }

    public JsonObject? ComposedNext { get; init; }
}
