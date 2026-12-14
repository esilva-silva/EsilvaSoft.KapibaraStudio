namespace EsilvaSoft.KapibaraStudio.LocalAi.Core;

/// <summary>Why no GPU memory budget is available for the DirectML agent.</summary>
public enum GpuBudgetUnavailableReason
{
    None,
    /// <summary>DirectML exists only on Windows: the DirectML agent is unavailable on this system.</summary>
    NotWindows,
    /// <summary>The runtime of this build reports no DirectML GPU device.</summary>
    NoDirectMlDevice,
    /// <summary>No DXGI adapter has the LUID or adapter number of the DirectML device.</summary>
    AdapterNotMatched,
    /// <summary>DXGI could not be queried on this machine.</summary>
    QueryFailed,
}

/// <summary>
/// Local video memory the operating system currently grants this process on the DirectML adapter
/// (<c>IDXGIAdapter3::QueryVideoMemoryInfo</c>, segment group local).
/// </summary>
public sealed record GpuMemoryBudget(string AdapterName, long BudgetBytes, long CurrentUsageBytes, long DedicatedBytes)
{
    /// <summary>What a new model can still use without exceeding the OS budget.</summary>
    public string? DeviceKey { get; init; }
    public bool IsIntegrated { get; init; }
    public long AvailableBytes => Math.Max(0, BudgetBytes - CurrentUsageBytes);

    /// <summary>
    /// True when DXGI could not report the live budget and the adapter's dedicated memory stands in for it; the
    /// selector then warns that the choice is an estimate.
    /// </summary>
    public bool IsEstimate { get; init; }
}

/// <summary>The budget of the DirectML adapter, or why there is none. Never falls back to CPU memory.</summary>
public sealed record GpuBudgetResult(GpuMemoryBudget? Budget, GpuBudgetUnavailableReason Reason)
{
    public static GpuBudgetResult Unavailable(GpuBudgetUnavailableReason reason) => new(null, reason);
    public static GpuBudgetResult Of(GpuMemoryBudget budget) => new(budget ?? throw new ArgumentNullException(nameof(budget)), GpuBudgetUnavailableReason.None);
}

/// <summary>Reads the live video memory budget of the adapter DirectML runs on.</summary>
public interface IGpuMemoryBudgetProbe
{
    Task<IReadOnlyList<GpuMemoryBudget>> QueryAllAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<GpuMemoryBudget>>([]);

    Task<GpuBudgetResult> QueryAsync(CancellationToken cancellationToken = default);
}

/// <summary>Physical memory still available to new allocations on this machine.</summary>
public interface ISystemMemoryProbe
{
    /// <summary>Available physical memory in bytes; null when the platform cannot report it.</summary>
    long? GetAvailablePhysicalBytes();
}
