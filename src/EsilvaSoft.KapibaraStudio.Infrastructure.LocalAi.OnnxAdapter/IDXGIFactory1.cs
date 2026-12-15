using System.Runtime.InteropServices;

namespace EsilvaSoft.KapibaraStudio.Infrastructure.LocalAi;

[ComImport, Guid("770aae78-f26f-4dba-a829-253c83d1b387"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IDXGIFactory1
{
    // IDXGIObject
    [PreserveSig] int SetPrivateData(in Guid name, uint size, IntPtr data);
    [PreserveSig] int SetPrivateDataInterface(in Guid name, IntPtr unknown);
    [PreserveSig] int GetPrivateData(in Guid name, ref uint size, IntPtr data);
    [PreserveSig] int GetParent(in Guid riid, out IntPtr parent);
    // IDXGIFactory
    [PreserveSig] int EnumAdapters(uint index, out IntPtr adapter);
    [PreserveSig] int MakeWindowAssociation(IntPtr window, uint flags);
    [PreserveSig] int GetWindowAssociation(out IntPtr window);
    [PreserveSig] int CreateSwapChain(IntPtr device, IntPtr description, out IntPtr swapChain);
    [PreserveSig] int CreateSoftwareAdapter(IntPtr module, out IntPtr adapter);
    // IDXGIFactory1
    [PreserveSig] int EnumAdapters1(uint index, [MarshalAs(UnmanagedType.IUnknown)] out object adapter);
    [PreserveSig] int IsCurrent();
}
