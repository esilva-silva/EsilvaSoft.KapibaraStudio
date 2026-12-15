using EsilvaSoft.KapibaraStudio.SystemAdapters;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Infrastructure;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Driver;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests;

internal sealed class ConsoleMongoTestServer(Process process, string uri, string version) : IDisposable
{
    public string Uri { get; } = uri;
    public string Version { get; } = version;
    public void Stop() { if (!process.HasExited) { process.Kill(true); process.WaitForExit(); } }
    public void Dispose() { Stop(); process.Dispose(); }
}
