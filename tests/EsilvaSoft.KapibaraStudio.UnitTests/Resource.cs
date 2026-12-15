using EsilvaSoft.KapibaraStudio.Infrastructure.LocalAi;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class Resource : IDisposable
{
    public int Disposals { get; private set; }
    public void Dispose() => Disposals++;
}
