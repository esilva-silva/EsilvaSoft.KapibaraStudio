using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace EsilvaSoft.KapibaraStudio.Infrastructure.LocalAi;

/// <summary>
/// DXGI adapters and their local video memory budget through COM interop with dxgi.dll, without extra packages:
/// <c>CreateDXGIFactory1</c>, <c>IDXGIFactory1::EnumAdapters1</c>, <c>IDXGIAdapter1::GetDesc1</c> and
/// <c>IDXGIAdapter3::QueryVideoMemoryInfo</c> (segment group local). Interfaces redeclare every inherited slot in
/// vtable order, as classic COM interop requires.
/// </summary>
[SupportedOSPlatform("windows")]
internal sealed class WindowsDxgiAdapterSource : IDxgiAdapterSource
{
    public static IDxgiAdapterSource Instance { get; } = new WindowsDxgiAdapterSource();

    private const int DxgiErrorNotFound = unchecked((int)0x887A0002);
    private const uint DxgiAdapterFlagSoftware = 2;
    private const int MemorySegmentGroupLocal = 0;
    private const int MaximumAdapters = 64;
    private static readonly Guid FactoryId = new("770aae78-f26f-4dba-a829-253c83d1b387");

    public IReadOnlyList<DxgiAdapterInfo> EnumerateAdapters()
    {
        var hr = CreateDXGIFactory1(FactoryId, out var factoryObject);
        if (hr < 0 || factoryObject is not IDXGIFactory1 factory)
            throw new InvalidOperationException("DXGI factory unavailable.");
        var result = new List<DxgiAdapterInfo>();
        try
        {
            for (uint index = 0; index < MaximumAdapters; index++)
            {
                hr = factory.EnumAdapters1(index, out var adapterObject);
                if (hr == DxgiErrorNotFound) break;
                if (hr < 0 || adapterObject is null) throw new InvalidOperationException("DXGI adapter enumeration failed.");
                try { result.Add(Describe(index, adapterObject)); }
                finally { Marshal.ReleaseComObject(adapterObject); }
            }
        }
        finally { Marshal.ReleaseComObject(factory); }
        return result;
    }

    private static DxgiAdapterInfo Describe(uint index, object adapterObject)
    {
        var adapter = (IDXGIAdapter1)adapterObject;
        if (adapter.GetDesc1(out var description) < 0) throw new InvalidOperationException("DXGI adapter description failed.");
        var luid = (ulong)(uint)description.LuidLowPart | (ulong)(uint)description.LuidHighPart << 32;
        var info = new DxgiAdapterInfo(index, luid, description.Description ?? "", checked((long)(ulong)description.DedicatedVideoMemory),
            (description.Flags & DxgiAdapterFlagSoftware) != 0)
        { VendorId = description.VendorId, DeviceId = description.DeviceId };
        // IDXGIAdapter3 needs Windows 10; the cast performs QueryInterface and fails on older systems.
        if (adapterObject is IDXGIAdapter3 adapter3 && adapter3.QueryVideoMemoryInfo(0, MemorySegmentGroupLocal, out var memory) >= 0)
            info = info with { BudgetBytes = ToBytes(memory.Budget), CurrentUsageBytes = ToBytes(memory.CurrentUsage) };
        if (adapterObject is IDXGIAdapter3 shared && shared.QueryVideoMemoryInfo(0, 1, out var nonLocal) >= 0)
            info = info with { NonLocalUsageBytes = ToBytes(nonLocal.CurrentUsage) };
        return info;
    }

    private static long ToBytes(ulong value) => value > long.MaxValue ? long.MaxValue : (long)value;

    [DllImport("dxgi.dll", ExactSpelling = true, PreserveSig = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int CreateDXGIFactory1(in Guid riid, [MarshalAs(UnmanagedType.IUnknown)] out object factory);
}
