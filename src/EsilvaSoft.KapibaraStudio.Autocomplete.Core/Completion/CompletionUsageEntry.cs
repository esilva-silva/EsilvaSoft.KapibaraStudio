namespace EsilvaSoft.KapibaraStudio.Autocomplete.Core.Completion;

internal sealed class CompletionUsageEntry
{
    private readonly object _gate = new();
    private double _signal;
    private DateTimeOffset _lastUpdated;
    private DateTimeOffset? _undoableAcceptance;

    public void Add(double value, DateTimeOffset now, TimeSpan decay, bool undoable)
    {
        lock (_gate)
        {
            DecayTo(now, decay);
            _signal += value;
            if (undoable) _undoableAcceptance = now;
        }
    }

    public bool TryUndo(DateTimeOffset now, TimeSpan decay, TimeSpan undoWindow)
    {
        lock (_gate)
        {
            if (_undoableAcceptance is not { } acceptedAt || now - acceptedAt > undoWindow) return false;
            DecayTo(now, decay);
            _signal -= 1;
            _undoableAcceptance = null;
            return true;
        }
    }

    public double GetUsage(DateTimeOffset now, TimeSpan decay)
    {
        lock (_gate)
        {
            DecayTo(now, decay);
            return 1 - Math.Exp(-_signal);
        }
    }

    private void DecayTo(DateTimeOffset now, TimeSpan decay)
    {
        if (_lastUpdated == default) { _lastUpdated = now; return; }
        if (now <= _lastUpdated) return;
        _signal *= Math.Exp(-(now - _lastUpdated).TotalSeconds / decay.TotalSeconds);
        _lastUpdated = now;
    }
}
