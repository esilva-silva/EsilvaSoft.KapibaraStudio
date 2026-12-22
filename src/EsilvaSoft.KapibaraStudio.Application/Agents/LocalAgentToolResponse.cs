using System.Text;
using System.Text.Json.Nodes;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;

/// <summary>
/// One rendered v2 tool message plus what the diagnostics may record about it (never its content).
/// <see cref="Reason"/> is one of: <c>error</c>, <c>user-json</c>, <c>not-allowed</c>, <c>not-tabular</c>,
/// <c>below-threshold</c>, <c>no-savings</c>, <c>selected</c>, <c>user-toon</c>, <c>too-large</c> or <c>fallback:&lt;type&gt;</c>.
/// </summary>
public sealed record LocalAgentToolResponse(string Text, LocalAgentToolResultFormat Format, string Reason, bool Cut, int JsonBytes)
{
    public int Bytes => Encoding.UTF8.GetByteCount(Text);

    /// <summary>The message as a JSON tree, whatever the text format; set when the tool succeeded with object data (KapiLab datasets).</summary>
    internal JsonObject? Message { get; init; }
}
