using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests;

[SuppressMessage("Interoperability", "SYSLIB1054:Use LibraryImportAttribute instead of DllImportAttribute",
    Justification = "Test-only Restart Manager structures contain fixed Unicode strings and an output array.")]
internal static class LiteDbTeardownDiagnosticsNative
{
    [DllImport("rstrtmgr.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static extern uint RmStartSession(out uint sessionHandle, uint flags, [Out] char[] sessionKey);

    [DllImport("rstrtmgr.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static extern uint RmRegisterResources(uint sessionHandle, uint fileCount, string[] fileNames,
        uint applicationCount, IntPtr applications, uint serviceCount, IntPtr serviceNames);

    [DllImport("rstrtmgr.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static extern uint RmGetList(uint sessionHandle, out uint needed, ref uint count,
        [In, Out] LiteDbTeardownDiagnosticsProcessInfo[] affectedApps, out uint rebootReasons);

    [DllImport("rstrtmgr.dll", ExactSpelling = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static extern uint RmEndSession(uint sessionHandle);
}
