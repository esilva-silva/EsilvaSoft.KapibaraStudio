using System.Diagnostics;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;

/// <summary>Samples resident memory only during measured repetitions; warm-up alone cannot set the peak.</summary>
internal sealed class AgentBenchWorkingSetSampler : IAsyncDisposable
{
    private readonly Process _process = Process.GetCurrentProcess();
    private readonly CancellationTokenSource _stop = new();
    private Task? _poll;
    private long _peak;
    private bool _stopped;

    public void Start()
    {
        if (_poll is not null || _stopped) return;
        SampleMemory();
        _poll = PollAsync();
    }

    private async Task PollAsync()
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(AgentBenchCommand.MemorySampleIntervalMs));
        try
        {
            while (await timer.WaitForNextTickAsync(_stop.Token).ConfigureAwait(false)) SampleMemory();
        }
        catch (OperationCanceledException) when (_stop.IsCancellationRequested) { }
    }

    private void SampleMemory()
    {
        _process.Refresh();
        _peak = Math.Max(_peak, _process.WorkingSet64);
    }

    public async Task<long> StopAsync()
    {
        if (_stopped) return _peak;
        _stopped = true;
        await _stop.CancelAsync().ConfigureAwait(false);
        if (_poll is not null)
        {
            await _poll.ConfigureAwait(false);
            SampleMemory();
        }
        return _peak;
    }

    public async ValueTask DisposeAsync()
    {
        try { await StopAsync().ConfigureAwait(false); }
        finally { _process.Dispose(); _stop.Dispose(); }
    }
}
