using System.Text.Json.Serialization;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Cli;

internal sealed record GuidanceSmokeReport(
    [property: JsonPropertyName("schema")] string Schema,
    [property: JsonPropertyName("status")] string Status,
    [property: JsonPropertyName("supported")] bool Supported,
    [property: JsonPropertyName("error")] string? Error,
    [property: JsonPropertyName("grammar_ok")] bool? GrammarOk,
    [property: JsonPropertyName("overhead_us_per_token")] double? OverheadUsPerToken,
    [property: JsonPropertyName("baseline_elapsed_ms")] double? BaselineElapsedMilliseconds,
    [property: JsonPropertyName("guided_elapsed_ms")] double? GuidedElapsedMilliseconds,
    [property: JsonPropertyName("baseline_tokens")] int? BaselineTokens,
    [property: JsonPropertyName("guided_tokens")] int? GuidedTokens,
    [property: JsonPropertyName("provider")] string? Provider,
    [property: JsonPropertyName("path")] string Path,
    [property: JsonPropertyName("baseline_executed")] bool BaselineExecuted,
    [property: JsonPropertyName("guided_executed")] bool GuidedExecuted,
    [property: JsonPropertyName("executed")] bool Executed = true);
