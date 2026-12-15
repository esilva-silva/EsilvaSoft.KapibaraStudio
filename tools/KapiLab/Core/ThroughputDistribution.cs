using System.Diagnostics;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;


/// <summary>Runtime-reported tokens per second; missing measurements are counted, never replaced with zero.</summary>
internal sealed record ThroughputDistribution(int SampleCount, int MissingCount, double? Minimum, double? Mean,
    double? P50, double? P95, double? P99, double? Maximum);
