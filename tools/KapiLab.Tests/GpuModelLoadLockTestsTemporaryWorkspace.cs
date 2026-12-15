using EsilvaSoft.KapibaraStudio.KapiLab.Core;
using EsilvaSoft.KapibaraStudio.KapiLab.GpuLockChild;
using NUnit.Framework;
using System.Diagnostics;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Tests;

internal sealed class GpuModelLoadLockTestsTemporaryWorkspace : IDisposable
{
    public GpuModelLoadLockTestsTemporaryWorkspace()
    {
        Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "kapilab-lock-tests", Guid.NewGuid().ToString("N"));
        System.IO.Directory.CreateDirectory(Path);
    }

    public string Path { get; }

    public void Dispose() => System.IO.Directory.Delete(Path, recursive: true);
}
