using System.Diagnostics;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;


internal sealed record AutocompleteBenchmarkOutcome(
    LatencySampleDisposition Disposition,
    TimeSpan? RuntimeTtft,
    string? Provider,
    string? Device,
    bool UsedFallback,
    string? Reason = null)
{
    public double? RuntimeTokensPerSecond { get; init; }
    public int PrefixCacheReusedTokens { get; init; }

    internal static (LatencySampleDisposition Disposition, string? Reason) ClassifyResult(
        bool hasCompletion, bool isComplete, LocalModelState state)
    {
        if (hasCompletion && !isComplete) return (LatencySampleDisposition.Truncated, "incomplete");
        if (hasCompletion) return (LatencySampleDisposition.Valid, null);
        return (state switch
        {
            LocalModelState.Failed or LocalModelState.Unsupported or LocalModelState.Invalid => LatencySampleDisposition.Failed,
            LocalModelState.NotLoaded or LocalModelState.NotInstalled or LocalModelState.Loading => LatencySampleDisposition.Refused,
            _ => LatencySampleDisposition.Null,
        }, null);
    }
}
