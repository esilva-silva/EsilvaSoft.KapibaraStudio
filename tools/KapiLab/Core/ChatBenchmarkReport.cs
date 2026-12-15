using System.Diagnostics;
using EsilvaSoft.KapibaraStudio.KapiLab.Cli;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;


internal sealed record ChatBenchmarkReport(int WarmupRequested, int WarmupExecuted, int Iterations,
    IReadOnlyList<ChatBenchmarkSample> Samples, LatencyStatistics Statistics, bool Complete, bool Cancelled,
    string? StopReason);
