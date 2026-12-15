using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Infrastructure.LocalAi;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class FakeDxgi(params DxgiAdapterInfo[] adapters) : IDxgiAdapterSource
{
    public Exception? Failure { get; init; }
    public int Calls { get; private set; }
    public IReadOnlyList<DxgiAdapterInfo> EnumerateAdapters()
    {
        Calls++;
        if (Failure is not null) throw Failure;
        return adapters;
    }
}
