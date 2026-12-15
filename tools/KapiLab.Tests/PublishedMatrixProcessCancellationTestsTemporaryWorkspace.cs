using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using EsilvaSoft.KapibaraStudio.KapiLab.GpuLockChild;
using NUnit.Framework;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Tests;

internal sealed class PublishedMatrixProcessCancellationTestsTemporaryWorkspace : IDisposable
{
    public PublishedMatrixProcessCancellationTestsTemporaryWorkspace()
    {
        Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "kapilab-published-matrix-cancel", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path);
        var childDirectory = Directory.CreateDirectory(System.IO.Path.Combine(Path, "child"));
        var source = System.IO.Path.GetDirectoryName(typeof(GpuLockChildAssemblyMarker).Assembly.Location)!;
        foreach (var file in Directory.EnumerateFiles(source))
            File.Copy(file, System.IO.Path.Combine(childDirectory.FullName, System.IO.Path.GetFileName(file)));
    }

    public string Path { get; }
    public void Dispose() => Directory.Delete(Path, recursive: true);
}
