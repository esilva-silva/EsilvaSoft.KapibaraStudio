using System.Runtime.InteropServices;

namespace EsilvaSoft.KapibaraStudio.Infrastructure.LocalAi;

[StructLayout(LayoutKind.Sequential)]
internal struct DxgiQueryVideoMemoryInfo
{
    public ulong Budget;
    public ulong CurrentUsage;
    public ulong AvailableForReservation;
    public ulong CurrentReservation;
}
