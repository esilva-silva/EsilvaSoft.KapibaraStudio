using System.Diagnostics;
using System.Globalization;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.Application;

internal sealed class MetadataCacheEntry
{
    public object? Value { get; set; }
    public DateTimeOffset LoadedAt { get; set; }
    public bool ForcedStale { get; set; }
    public Task? Loading { get; set; }
    public int Failures { get; set; }
    public DateTimeOffset RetryAfter { get; set; }
    public long LastAccess { get; set; }
    /// <summary>Advanced under the gate by every change of value or validity; loads and samples capture it before awaiting.</summary>
    public long Generation { get; set; }
}
