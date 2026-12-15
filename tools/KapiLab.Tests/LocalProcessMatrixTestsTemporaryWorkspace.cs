using System.Reflection;
using System.Text.Json;
using EsilvaSoft.KapibaraStudio.KapiLab.Cli;
using EsilvaSoft.KapibaraStudio.KapiLab.Core;
using EsilvaSoft.KapibaraStudio.KapiLab.GpuLockChild;
using NUnit.Framework;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Tests;

internal sealed class LocalProcessMatrixTestsTemporaryWorkspace : IDisposable
{
    public LocalProcessMatrixTestsTemporaryWorkspace()
    {
        Path = System.IO.Path.Combine(TestContext.CurrentContext.WorkDirectory, "matrix-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path);
        var childDirectory = Directory.CreateDirectory(System.IO.Path.Combine(Path, "child"));
        var source = System.IO.Path.GetDirectoryName(typeof(GpuLockChildAssemblyMarker).Assembly.Location)!;
        foreach (var file in Directory.EnumerateFiles(source))
            File.Copy(file, System.IO.Path.Combine(childDirectory.FullName, System.IO.Path.GetFileName(file)));
    }
    public string Path { get; }
    public void Dispose() => Directory.Delete(Path, recursive: true);
}
