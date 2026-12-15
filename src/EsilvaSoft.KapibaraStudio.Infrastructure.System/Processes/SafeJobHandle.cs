using Microsoft.Win32.SafeHandles;

namespace EsilvaSoft.KapibaraStudio.SystemAdapters.Processes;

internal sealed class SafeJobHandle() : SafeHandleZeroOrMinusOneIsInvalid(ownsHandle: true)
{
    protected override bool ReleaseHandle() => ProcessTreeNativeMethods.CloseHandle(handle);
}
