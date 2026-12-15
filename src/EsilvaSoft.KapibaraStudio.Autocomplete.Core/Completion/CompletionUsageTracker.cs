using System.Collections.Concurrent;

namespace EsilvaSoft.KapibaraStudio.Autocomplete.Core.Completion;

/// <summary>
/// Session-only, decaying completion-use signal. It intentionally stores names only;
/// no document values, credentials, or data are retained.
/// </summary>
public sealed class CompletionUsageTracker
{
    private static readonly TimeSpan DefaultDecay = TimeSpan.FromMinutes(30);
    private static readonly TimeSpan DefaultUndoWindow = TimeSpan.FromSeconds(5);
    private readonly ConcurrentDictionary<CompletionUsageKey, CompletionUsageEntry> _entries = [];
    private readonly TimeProvider _clock;
    private readonly TimeSpan _decay;
    private readonly TimeSpan _undoWindow;

    public CompletionUsageTracker(TimeProvider? clock = null, TimeSpan? decay = null, TimeSpan? undoWindow = null)
    {
        _clock = clock ?? TimeProvider.System;
        _decay = decay ?? DefaultDecay;
        _undoWindow = undoWindow ?? DefaultUndoWindow;
        if (_decay <= TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(decay));
        if (_undoWindow < TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(undoWindow));
    }

    public void RecordAccepted(CompletionUsageKey key) => GetEntry(key).Add(1, _clock.GetUtcNow(), _decay, true);

    /// <summary>Records a negative signal only when the most recent acceptance is undone promptly.</summary>
    public bool RecordUndone(CompletionUsageKey key)
    {
        ArgumentNullException.ThrowIfNull(key);
        return _entries.TryGetValue(key, out var entry) && entry.TryUndo(_clock.GetUtcNow(), _decay, _undoWindow);
    }

    /// <summary>Returns 1 - exp(-signal), where signal is the decayed signed acceptance sum.</summary>
    public double GetUsage(CompletionUsageKey key)
    {
        ArgumentNullException.ThrowIfNull(key);
        return _entries.TryGetValue(key, out var entry) ? entry.GetUsage(_clock.GetUtcNow(), _decay) : 0;
    }

    private CompletionUsageEntry GetEntry(CompletionUsageKey key)
    {
        ArgumentNullException.ThrowIfNull(key);
        return _entries.GetOrAdd(key, static _ => new CompletionUsageEntry());
    }
}
