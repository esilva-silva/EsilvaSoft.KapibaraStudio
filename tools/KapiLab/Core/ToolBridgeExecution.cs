using System.Text.Json;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;

/// <summary>The captured execution of a bridge conversation; documents are Extended JSON.</summary>
internal sealed record ToolBridgeExecution(string? Status = null, string? ErrorCode = null, string? Errors = null, string? Log = null,
    string? Collection = null, JsonElement[]? Documents = null);
