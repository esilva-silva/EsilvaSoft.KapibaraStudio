using System.Diagnostics;
using EsilvaSoft.KapibaraStudio.KapiLab.Cli;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;


internal sealed record ChatBenchmarkSample(int RecordIndex, int Iteration, LatencySampleDisposition Disposition,
    TimeSpan ObservedWall, TimeSpan? RuntimeTimeToFirstToken, TimeSpan? RuntimeElapsed,
    int? GeneratedTokens, string? Provider, bool? UsedCpuFallback, string? Reason);
