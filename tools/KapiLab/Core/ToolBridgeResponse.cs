using System.Text.Json;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;

/// <summary>One answer line of <c>samples tools-bridge</c>; absent fields are omitted.</summary>
internal sealed record ToolBridgeResponse(string? Id)
{
    public string? Error { get; init; }
    public JsonElement? Tools { get; init; }
    public IReadOnlyList<string>? Announced { get; init; }
    public int? MaxToolCalls { get; init; }
    public string? Content { get; init; }
    public string? Format { get; init; }
    public string? Reason { get; init; }
    public bool? Cut { get; init; }
    public string? ErrorCode { get; init; }
    public string? Refused { get; init; }
    public string? Proposed { get; init; }
    public IReadOnlyList<ToolFormatDatasetMessage>? Messages { get; init; }
}
