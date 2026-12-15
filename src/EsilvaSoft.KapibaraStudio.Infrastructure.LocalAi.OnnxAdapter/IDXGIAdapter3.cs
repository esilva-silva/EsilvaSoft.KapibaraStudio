using System.Runtime.InteropServices;

namespace EsilvaSoft.KapibaraStudio.Infrastructure.LocalAi;

[ComImport, Guid("645967a4-1392-4310-a798-8053ce3e93fd"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IDXGIAdapter3
{
    [PreserveSig] int SetPrivateData(in Guid name, uint size, IntPtr data);
    [PreserveSig] int SetPrivateDataInterface(in Guid name, IntPtr unknown);
    [PreserveSig] int GetPrivateData(in Guid name, ref uint size, IntPtr data);
    [PreserveSig] int GetParent(in Guid riid, out IntPtr parent);
    [PreserveSig] int EnumOutputs(uint index, out IntPtr output);
    [PreserveSig] int GetDesc(IntPtr description);
    [PreserveSig] int CheckInterfaceSupport(in Guid name, out long version);
    [PreserveSig] int GetDesc1(IntPtr description);
    // IDXGIAdapter2
    [PreserveSig] int GetDesc2(IntPtr description);
    // IDXGIAdapter3
    [PreserveSig] int RegisterHardwareContentProtectionTeardownStatusEvent(IntPtr eventHandle, out uint cookie);
    [PreserveSig] int UnregisterHardwareContentProtectionTeardownStatus(uint cookie);
    [PreserveSig] int QueryVideoMemoryInfo(uint nodeIndex, int segmentGroup, out DxgiQueryVideoMemoryInfo info);
}
