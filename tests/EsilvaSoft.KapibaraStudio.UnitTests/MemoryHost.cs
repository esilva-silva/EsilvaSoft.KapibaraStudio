using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Infrastructure;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class MemoryHost : IHostEnvironmentSnapshot
{
    public Dictionary<string, string> Values { get; } = new(StringComparer.Ordinal);
    public int Captures { get; private set; }
    public IReadOnlyDictionary<string, string> Capture()
    {
        Captures++;
        return Values;
    }
}
