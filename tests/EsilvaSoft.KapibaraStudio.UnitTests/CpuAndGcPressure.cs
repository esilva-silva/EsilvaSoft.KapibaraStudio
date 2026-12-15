using EsilvaSoft.KapibaraStudio.LocalAi.Core;
using System.Reflection;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;
using EsilvaSoft.KapibaraStudio.Infrastructure;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class CpuAndGcPressure : IDisposable
{
    private readonly Thread[] _threads;
    private volatile bool _stop;

    public CpuAndGcPressure(int threads)
    {
        _threads = Enumerable.Range(0, threads).Select(_ => new Thread(() =>
        {
            long iteration = 0;
            while (!_stop) if ((++iteration & 0x3FFF) == 0) GC.KeepAlive(new byte[4_000_000]);
        }) { IsBackground = true }).ToArray();
        foreach (var thread in _threads) thread.Start();
    }

    public void Dispose()
    {
        _stop = true;
        foreach (var thread in _threads) thread.Join();
    }
}
