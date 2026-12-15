namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;


/// <param name="Disposition">How the operation completed.</param>
/// <param name="ObservedLatency">End-to-end latency visible to the caller, when observed.</param>
/// <param name="RuntimeLatency">Model/runtime execution latency, when reported by the runtime.</param>
internal sealed record LatencySample(
    LatencySampleDisposition Disposition,
    TimeSpan? ObservedLatency = null,
    TimeSpan? RuntimeLatency = null);
