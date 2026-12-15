using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Completion;

namespace EsilvaSoft.KapibaraStudio.Testing;

/// <summary>
/// Relógio manual com temporizadores próprios. O coordenador usa <see cref="TimeProvider"/> justamente para que o
/// atraso seja avançado pelo teste, sem espera real e sem tolerância de tempo de parede.
/// </summary>
internal sealed class ManualTimeProvider(DateTimeOffset? start = null) : TimeProvider
{
    private readonly object _gate = new();
    private readonly List<ManualTimeProviderTimer> _timers = [];
    private DateTimeOffset _now = start ?? new DateTimeOffset(2026, 9, 18, 12, 0, 0, TimeSpan.Zero);

    public override DateTimeOffset GetUtcNow() { lock (_gate) return _now; }
    public override long GetTimestamp() { lock (_gate) return _now.UtcTicks; }
    public override long TimestampFrequency => TimeSpan.TicksPerSecond;

    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        ArgumentNullException.ThrowIfNull(callback);
        ManualTimeProviderTimer timer;
        lock (_gate)
        {
            timer = new ManualTimeProviderTimer(this, callback, state);
            _timers.Add(timer);
        }
        timer.Change(dueTime, period);
        return timer;
    }

    /// <summary>Avança o relógio e dispara, fora do bloqueio, tudo o que venceu.</summary>
    public void Advance(TimeSpan delta)
    {
        ManualTimeProviderTimer[] due;
        lock (_gate)
        {
            _now += delta;
            due = _timers.Where(timer => timer.IsDue(_now)).ToArray();
        }
        foreach (var timer in due) timer.Fire();
    }

    public DateTimeOffset Now => GetUtcNow();
    internal void Remove(ManualTimeProviderTimer timer) { lock (_gate) _timers.Remove(timer); }
}
