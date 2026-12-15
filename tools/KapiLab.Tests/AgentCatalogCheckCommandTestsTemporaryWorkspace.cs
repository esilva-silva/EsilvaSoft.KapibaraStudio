using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using EsilvaSoft.KapibaraStudio.KapiLab.Cli;
using EsilvaSoft.KapibaraStudio.KapiLab.Core;
using NUnit.Framework;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Tests;

internal sealed class AgentCatalogCheckCommandTestsTemporaryWorkspace : IDisposable
{
    public AgentCatalogCheckCommandTestsTemporaryWorkspace()
    {
        Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "kapilab-catalog-check-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(System.IO.Path.Combine(Path, "data", "lab"));
    }
    public string Path { get; }
    public void Dispose() => Directory.Delete(Path, recursive: true);
}
