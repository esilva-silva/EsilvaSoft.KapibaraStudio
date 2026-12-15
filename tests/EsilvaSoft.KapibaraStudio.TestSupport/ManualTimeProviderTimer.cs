using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Completion;

namespace EsilvaSoft.KapibaraStudio.Testing;

internal sealed class ManualTimeProviderTimer(ManualTimeProvider owner, TimerCallback callback, object? state) : ITimer
{
    private readonly object _gate = new();
    private DateTimeOffset? _due;
    private TimeSpan _period = Timeout.InfiniteTimeSpan;

    public bool Change(TimeSpan dueTime, TimeSpan period)
    {
        lock (_gate)
        {
            _due = dueTime == Timeout.InfiniteTimeSpan ? null : owner.Now + dueTime;
            _period = period;
        }
        return true;
    }

    public bool IsDue(DateTimeOffset now) { lock (_gate) return _due is { } due && now >= due; }

    public void Fire()
    {
        lock (_gate) _due = _period == Timeout.InfiniteTimeSpan ? null : owner.Now + _period;
        callback(state);
    }

    public void Dispose() { lock (_gate) _due = null; owner.Remove(this); }
    public ValueTask DisposeAsync() { Dispose(); return ValueTask.CompletedTask; }
}
