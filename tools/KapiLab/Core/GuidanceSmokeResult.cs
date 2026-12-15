using System.Text.Json.Serialization;
using Microsoft.ML.OnnxRuntimeGenAI;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;


internal sealed record GuidanceSmokeResult(
    [property: JsonPropertyName("schema")] string Schema,
    [property: JsonPropertyName("supported")] bool Supported,
    [property: JsonPropertyName("error")] string? Error,
    [property: JsonPropertyName("grammar_ok")] bool? GrammarOk,
    [property: JsonPropertyName("overhead_us_per_token")] double? OverheadUsPerToken);
