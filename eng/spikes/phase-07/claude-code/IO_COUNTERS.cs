using System;
using System.Runtime.InteropServices;

namespace SlopSpike
{
[StructLayout(LayoutKind.Sequential)]
internal struct IO_COUNTERS
        {
            public ulong ReadOperationCount, WriteOperationCount, OtherOperationCount, ReadTransferCount, WriteTransferCount, OtherTransferCount;
        }

}
