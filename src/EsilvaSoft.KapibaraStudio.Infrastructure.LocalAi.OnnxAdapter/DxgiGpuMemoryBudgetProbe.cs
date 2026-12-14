using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;

namespace EsilvaSoft.KapibaraStudio.Infrastructure.LocalAi;

/// <summary>
/// One DXGI adapter as <c>IDXGIFactory1::EnumAdapters1</c> reports it. <see cref="Index"/> is the enumeration number
/// (what WinML calls <c>DxgiAdapterNumber</c>); the budget fields are null when <c>IDXGIAdapter3</c> is unavailable.
/// </summary>
public sealed record DxgiAdapterInfo(uint Index, ulong Luid, string Description, long DedicatedVideoMemoryBytes, bool IsSoftware = false)
{
    public uint VendorId { get; init; }
    public uint DeviceId { get; init; }
    public string DeviceKey => FormattableString.Invariant($"dml-{VendorId:x4}-{DeviceId:x4}");
    public long NonLocalUsageBytes { get; init; }
    public long? BudgetBytes { get; init; }
    public long? CurrentUsageBytes { get; init; }
}

/// <summary>Enumerates DXGI adapters; replaced by a fake in tests, so the matching never needs a GPU.</summary>
public interface IDxgiAdapterSource
{
    /// <exception cref="InvalidOperationException">DXGI could not be created or queried.</exception>
    IReadOnlyList<DxgiAdapterInfo> EnumerateAdapters();
}

/// <summary>
/// Budget of the adapter DirectML runs on, Windows only. The DirectML device comes from the WinML EP devices (the one
/// with the most dedicated memory, the same rule <see cref="OnnxHardwareProbe"/> shows) and is matched to a DXGI adapter
/// by LUID, or by <c>DxgiAdapterNumber</c> when the runtime reports no LUID; never by its position in either list.
/// Without DirectML (Linux, or no device) the answer is "unavailable" with the reason; it never measures CPU memory instead.
/// </summary>
public sealed class DxgiGpuMemoryBudgetProbe(IDxgiAdapterSource? adapters = null, Func<IReadOnlyList<OnnxEpDevice>>? devices = null,
    Func<bool>? isWindows = null) : IGpuMemoryBudgetProbe
{
    public const string DirectMlProvider = "DmlExecutionProvider";

    private readonly Func<bool> _isWindows = isWindows ?? OperatingSystem.IsWindows;
    private readonly Func<IReadOnlyList<OnnxEpDevice>> _devices = devices ?? OnnxHardwareProbe.EnumerateDevices;

    public Task<GpuBudgetResult> QueryAsync(CancellationToken cancellationToken = default) =>
        Task.Run(Query, cancellationToken);

    public Task<IReadOnlyList<GpuMemoryBudget>> QueryAllAsync(CancellationToken cancellationToken = default) =>
        Task.Run<IReadOnlyList<GpuMemoryBudget>>(() => Enumerate().Select(adapter =>
            new GpuMemoryBudget(adapter.Description, adapter.BudgetBytes ?? adapter.DedicatedVideoMemoryBytes,
                adapter.CurrentUsageBytes ?? 0, adapter.DedicatedVideoMemoryBytes)
            {
                DeviceKey = adapter.DeviceKey, IsEstimate = adapter.BudgetBytes is null,
                IsIntegrated = adapter.DedicatedVideoMemoryBytes < 1024L * 1024 * 1024
                    || adapter.Description.Contains("Iris", StringComparison.OrdinalIgnoreCase)
            }).ToArray(), cancellationToken);

    public IReadOnlyList<DxgiAdapterInfo> Enumerate()
    {
        if (!_isWindows()) return [];
        try
        {
            var source = adapters ?? (OperatingSystem.IsWindows() ? WindowsDxgiAdapterSource.Instance : null);
            if (source is null) return [];
            var list = source.EnumerateAdapters();
            return _devices().Where(d => d.ExecutionProvider == DirectMlProvider && d.Kind == AiAccelerationMode.Gpu)
                .Select(d => Match(d, list)).OfType<DxgiAdapterInfo>().DistinctBy(d => d.Luid)
                .Where(d => d.VendorId != 0 && list.Count(other => other.DeviceKey == d.DeviceKey) == 1)
                .OrderByDescending(d => d.DedicatedVideoMemoryBytes).ToArray();
        }
        catch (Exception ex) when (ex is InvalidOperationException or DllNotFoundException or EntryPointNotFoundException
            or System.Runtime.InteropServices.COMException or InvalidCastException or TypeInitializationException or BadImageFormatException)
        {
            return [];
        }
    }

    public GpuBudgetResult Query()
    {
        if (!_isWindows()) return GpuBudgetResult.Unavailable(GpuBudgetUnavailableReason.NotWindows);
        IReadOnlyList<OnnxEpDevice> reported;
        try { reported = _devices(); }
        catch (Exception ex) when (ex is InvalidOperationException or DllNotFoundException or EntryPointNotFoundException or TypeInitializationException or BadImageFormatException)
        {
            return GpuBudgetResult.Unavailable(GpuBudgetUnavailableReason.NoDirectMlDevice);
        }
        if (SelectDirectMlDevice(reported) is not { } device) return GpuBudgetResult.Unavailable(GpuBudgetUnavailableReason.NoDirectMlDevice);
        IReadOnlyList<DxgiAdapterInfo> list;
        try
        {
            var source = adapters ?? (OperatingSystem.IsWindows() ? WindowsDxgiAdapterSource.Instance : throw new InvalidOperationException("DXGI exists only on Windows."));
            list = source.EnumerateAdapters();
        }
        catch (Exception ex) when (ex is InvalidOperationException or DllNotFoundException or EntryPointNotFoundException or System.Runtime.InteropServices.COMException or InvalidCastException)
        {
            return Estimate(device) ?? GpuBudgetResult.Unavailable(GpuBudgetUnavailableReason.QueryFailed);
        }
        if (Match(device, list) is not { } adapter) return GpuBudgetResult.Unavailable(GpuBudgetUnavailableReason.AdapterNotMatched);
        if (adapter.BudgetBytes is { } budget && adapter.CurrentUsageBytes is { } usage)
            return GpuBudgetResult.Of(new(Name(device, adapter), budget, usage, adapter.DedicatedVideoMemoryBytes));
        // An adapter without IDXGIAdapter3 still has dedicated memory; the selector marks the choice as an estimate.
        return GpuBudgetResult.Of(new(Name(device, adapter), adapter.DedicatedVideoMemoryBytes, 0, adapter.DedicatedVideoMemoryBytes) { IsEstimate = true });
    }

    /// <summary>The DirectML GPU device ONNX Runtime uses: most dedicated memory first, then the lowest adapter number.</summary>
    public static OnnxEpDevice? SelectDirectMlDevice(IReadOnlyList<OnnxEpDevice> devices) =>
        devices.Where(device => device.ExecutionProvider == DirectMlProvider && device.Kind == AiAccelerationMode.Gpu)
            .OrderByDescending(device => device.MemoryBytes ?? -1).ThenBy(device => device.AdapterIndex ?? int.MaxValue).FirstOrDefault();

    /// <summary>The DXGI adapter of a WinML device: by LUID when reported, otherwise by DXGI adapter number. Software adapters never match.</summary>
    public static DxgiAdapterInfo? Match(OnnxEpDevice device, IReadOnlyList<DxgiAdapterInfo> adapters)
    {
        ArgumentNullException.ThrowIfNull(device);
        ArgumentNullException.ThrowIfNull(adapters);
        var hardware = adapters.Where(adapter => !adapter.IsSoftware);
        if (device.Luid is { } luid) return hardware.FirstOrDefault(adapter => adapter.Luid == luid);
        if (device.AdapterIndex is { } number and >= 0) return hardware.FirstOrDefault(adapter => adapter.Index == (uint)number);
        return null;
    }

    private static GpuBudgetResult? Estimate(OnnxEpDevice device) =>
        device.MemoryBytes is { } memory and > 0
            ? GpuBudgetResult.Of(new(device.Description ?? "DirectML", memory, 0, memory) { IsEstimate = true })
            : null;

    private static string Name(OnnxEpDevice device, DxgiAdapterInfo adapter) =>
        adapter.Description.Length > 0 ? adapter.Description : device.Description ?? "DirectML";
}
