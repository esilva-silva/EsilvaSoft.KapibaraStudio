using System.Runtime.InteropServices;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests;
[StructLayout(LayoutKind.Sequential)]
internal struct LiteDbTeardownDiagnosticsUniqueProcess
{
    internal uint ProcessId;
    internal System.Runtime.InteropServices.ComTypes.FILETIME StartTime;
}
