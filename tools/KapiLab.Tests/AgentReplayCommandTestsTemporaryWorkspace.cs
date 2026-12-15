using System.Text.Json;
using EsilvaSoft.KapibaraStudio.KapiLab.Core;
using NUnit.Framework;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Tests;

internal sealed class AgentReplayCommandTestsTemporaryWorkspace : IDisposable
{
    public AgentReplayCommandTestsTemporaryWorkspace() { Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "kapilab-agent-replay-tests", Guid.NewGuid().ToString("N")); Directory.CreateDirectory(Path); }
    public string Path { get; }
    public void Dispose() { if (Directory.Exists(Path)) Directory.Delete(Path, recursive: true); }
}
