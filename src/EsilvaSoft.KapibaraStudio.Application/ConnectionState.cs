using System.Diagnostics;
using System.Globalization;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.Application;

internal sealed class ConnectionState(ConnectionProfile profile, int maximumConcurrentLoads) : IDisposable
{
    private readonly CancellationTokenSource _cancellation = new();
    private readonly object _lifetimeGate = new();
    private int _loads;
    private bool _disposeRequested;
    private bool _cancellationCompleted;
    public ConnectionProfile Profile { get; } = profile;
    public CancellationToken Token => _cancellation.Token;
    /// <summary>Caps concurrent background loads of this connection; a burst of distinct keys queues past this bound.</summary>
    public SemaphoreSlim LoadGate { get; } = new(maximumConcurrentLoads);

    // SemaphoreSlim.Dispose is unsafe while WaitAsync/Release are in flight. Register before Task.Run,
    // cancel immediately on disconnect, and dispose only after every captured load has finished.
    public void RegisterLoad() { lock (_lifetimeGate) _loads++; }

    public void ReleaseLoad()
    {
        lock (_lifetimeGate)
        {
            _loads--;
            if (_cancellationCompleted && _loads == 0) DisposeResources();
        }
    }

    public void Dispose()
    {
        lock (_lifetimeGate)
        {
            if (_disposeRequested) return;
            _disposeRequested = true;
        }
        _cancellation.Cancel();
        lock (_lifetimeGate)
        {
            _cancellationCompleted = true;
            if (_loads == 0) DisposeResources();
        }
    }

    private void DisposeResources()
    {
        _cancellation.Dispose();
        LoadGate.Dispose();
    }
}
