using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Infrastructure;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class SecretServicePromptTestSubscription : IDisposable
{
    public bool Disposed { get; private set; }
    public void Dispose() => Disposed = true;
}
