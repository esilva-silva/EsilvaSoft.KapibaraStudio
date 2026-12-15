namespace EsilvaSoft.KapibaraStudio.LocalAi.Core;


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
