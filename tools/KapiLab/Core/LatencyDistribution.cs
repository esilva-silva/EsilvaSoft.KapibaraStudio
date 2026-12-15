namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;


/// <summary>
/// Aggregated latencies. Statistics are null when there are no measurements; missing values are
/// counted separately and are never substituted with zero.
/// </summary>
internal sealed record LatencyDistribution(
    int SampleCount,
    int MissingCount,
    TimeSpan? Minimum,
    TimeSpan? Mean,
    TimeSpan? P50,
    TimeSpan? P95,
    TimeSpan? P99,
    TimeSpan? Maximum);
