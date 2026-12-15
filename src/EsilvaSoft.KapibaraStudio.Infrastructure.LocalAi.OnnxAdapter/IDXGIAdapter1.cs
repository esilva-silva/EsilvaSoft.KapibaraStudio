using System.Runtime.InteropServices;

namespace EsilvaSoft.KapibaraStudio.Infrastructure.LocalAi;

[ComImport, Guid("29038f61-3839-4626-91fd-086879011a05"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IDXGIAdapter1
{
    [PreserveSig] int SetPrivateData(in Guid name, uint size, IntPtr data);
    [PreserveSig] int SetPrivateDataInterface(in Guid name, IntPtr unknown);
    [PreserveSig] int GetPrivateData(in Guid name, ref uint size, IntPtr data);
    [PreserveSig] int GetParent(in Guid riid, out IntPtr parent);
    // IDXGIAdapter
    [PreserveSig] int EnumOutputs(uint index, out IntPtr output);
    [PreserveSig] int GetDesc(IntPtr description);
    [PreserveSig] int CheckInterfaceSupport(in Guid name, out long version);
    // IDXGIAdapter1
    [PreserveSig] int GetDesc1(out DxgiAdapterDesc1 description);
}
