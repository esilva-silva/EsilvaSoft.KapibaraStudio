using System.Text.Json;
using EsilvaSoft.KapibaraStudio.KapiLab.Cli;
using NUnit.Framework;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Tests;

internal sealed class ParityCommandTestsTemporaryWorkspace : IDisposable
{
    public ParityCommandTestsTemporaryWorkspace() => Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "kapilab-parity-tests", Guid.NewGuid().ToString("N"));
    public string Path { get; }

    public void Write(string relativePath, string content)
    {
        var path = System.IO.Path.Combine(Path, relativePath.Replace('/', System.IO.Path.DirectorySeparatorChar));
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path)!);
        File.WriteAllText(path, content);
    }

    public void Dispose()
    {
        if (Directory.Exists(Path)) Directory.Delete(Path, recursive: true);
    }
}
