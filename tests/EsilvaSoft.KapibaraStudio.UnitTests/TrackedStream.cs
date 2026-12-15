using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using EsilvaSoft.KapibaraStudio.Infrastructure.LocalAi;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class TrackedStream : MemoryStream
{
    public bool Disposed { get; private set; }
    protected override void Dispose(bool disposing) { Disposed = true; base.Dispose(disposing); }
}
