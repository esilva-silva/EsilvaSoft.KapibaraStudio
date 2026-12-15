using System.Text.Json.Serialization;
using Microsoft.ML.OnnxRuntimeGenAI;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;


internal sealed record GuidanceSmokeMeasurement(
    bool Supported,
    string? Error,
    bool? GrammarOk,
    TimeSpan BaselineElapsed,
    TimeSpan GuidedElapsed,
    int OutputTokens);
