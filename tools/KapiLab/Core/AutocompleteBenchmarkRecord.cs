using System.Diagnostics;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;


internal sealed record AutocompleteBenchmarkRecord(
    string Schema,
    string Id,
    string Type,
    int Iteration,
    string Outcome,
    double ObservedLatencyMilliseconds,
    double? RuntimeTtftMilliseconds,
    double? RuntimeTokensPerSecond,
    string? Provider,
    string? Device,
    bool UsedFallback,
    string? Reason)
{
    public int PrefixCacheReusedTokens { get; init; }
}
