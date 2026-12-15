using System.Runtime.InteropServices;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests;

[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
internal struct LiteDbTeardownDiagnosticsProcessInfo
{
    internal LiteDbTeardownDiagnosticsUniqueProcess Process;
    [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)] internal string AppName;
    [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)] internal string ServiceShortName;
    internal int ApplicationType;
    internal uint AppStatus;
    internal uint SessionId;
    [MarshalAs(UnmanagedType.Bool)] internal bool Restartable;
}
