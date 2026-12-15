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
