using System.Diagnostics;
using EsilvaSoft.KapibaraStudio.KapiLab.Cli;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;

internal sealed record ChatBenchmarkOutcome(LatencySampleDisposition Disposition, TimeSpan? RuntimeTimeToFirstToken,
    TimeSpan? RuntimeElapsed, int? GeneratedTokens, string? Provider, bool? UsedCpuFallback, string? Reason = null);
