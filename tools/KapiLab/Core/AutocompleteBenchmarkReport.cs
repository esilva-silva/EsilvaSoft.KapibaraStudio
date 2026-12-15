using System.Diagnostics;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;


internal sealed record AutocompleteBenchmarkReport(
    string Schema,
    int WarmupRequested,
    int WarmupExecuted,
    int Iterations,
    bool Complete,
    bool Cancelled,
    int MeasuredSamples,
    LatencyStatistics Statistics,
    ThroughputDistribution RuntimeTokensPerSecond,
    IReadOnlyList<AutocompleteBenchmarkRecord> Records);
