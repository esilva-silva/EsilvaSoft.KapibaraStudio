using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;

namespace EsilvaSoft.KapibaraStudio.Application;

/// <summary>
/// Releases the loaded local model when the machine runs short of memory (plan B5): the process exceeds the GPU budget
/// the operating system grants it (model on the GPU), or available physical memory drops below a floor. The release
/// only happens when no generation, load or queued request uses the model; an active turn is never interrupted.
/// </summary>
public sealed class LocalModelMemoryPressureMonitor(ILocalAiModelService models, IGpuMemoryBudgetProbe? gpu = null, ISystemMemoryProbe? memory = null,
    TimeProvider? timeProvider = null) : IAsyncDisposable
{
    public static readonly TimeSpan DefaultInterval = TimeSpan.FromSeconds(30);
    public const long DefaultMinimumAvailableRamBytes = 512L * 1024 * 1024;

    private readonly TimeProvider _clock = timeProvider ?? TimeProvider.System;
    private readonly SemaphoreSlim _checking = new(1, 1);
    private ITimer? _timer;
    private int _disposed;

    public long MinimumAvailableRamBytes { get; init; } = DefaultMinimumAvailableRamBytes;

    /// <summary>Starts periodic checks; checks run only while a model is loaded and never load one.</summary>
    public void Start(TimeSpan? interval = null)
    {
        ObjectDisposedException.ThrowIf(Volatile.Read(ref _disposed) != 0, this);
        var period = interval ?? DefaultInterval;
        _timer ??= _clock.CreateTimer(_ => _ = CheckQuietlyAsync(), null, period, period);
    }

    /// <summary>One check: true when a model was released because of memory pressure.</summary>
    public async Task<bool> CheckAsync(CancellationToken cancellationToken = default)
    {
        if (models.LoadedModel is null) return false;
        if (!await _checking.WaitAsync(0, cancellationToken).ConfigureAwait(false)) return false;
        try
        {
            if (!await IsUnderPressureAsync(cancellationToken).ConfigureAwait(false)) return false;
            return await models.ReleaseUnderMemoryPressureAsync().ConfigureAwait(false);
        }
        finally { _checking.Release(); }
    }

    private async Task<bool> IsUnderPressureAsync(CancellationToken cancellationToken)
    {
        if (memory?.GetAvailablePhysicalBytes() is { } available && available < MinimumAvailableRamBytes) return true;
        if (gpu is null || models.Status.Backend != AiAccelerationMode.Gpu) return false;
        if (models.Status.DewRoute is { } route)
        {
            var all = await gpu.QueryAllAsync(cancellationToken).ConfigureAwait(false);
            return all.Any(item => item.DeviceKey == route.Key && !item.IsEstimate && item.CurrentUsageBytes > item.BudgetBytes);
        }
        var budget = await gpu.QueryAsync(cancellationToken).ConfigureAwait(false);
        // Over budget is the operating system telling this process to give video memory back.
        return budget.Budget is { IsEstimate: false } live && live.CurrentUsageBytes > live.BudgetBytes;
    }

    private async Task CheckQuietlyAsync()
    {
        try { await CheckAsync().ConfigureAwait(false); }
        catch (Exception) { /* A failed probe never stops the application; the next tick tries again. */ }
    }

    public ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0) return ValueTask.CompletedTask;
        _timer?.Dispose();
        return ValueTask.CompletedTask;
    }
}
