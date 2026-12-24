using System.Text.Json;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;

/// <summary>One line of <c>samples tools-bridge</c>; which fields apply depends on <see cref="Op"/> (open, call or close).</summary>
internal sealed record ToolBridgeRequest(string Op, string Id, KapiSimDomain? Domain = null, string? Collection = null, string? Message = null,
    string[]? Tools = null, string? Buffer = null, Dictionary<string, string>? Files = null, ToolBridgeExecution? Execution = null,
    bool Schema = true, string? Format = null, string? Tool = null, JsonElement? Arguments = null, string? Text = null);
