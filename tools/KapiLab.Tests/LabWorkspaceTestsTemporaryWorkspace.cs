using EsilvaSoft.KapibaraStudio.KapiLab.Core;
using NUnit.Framework;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Tests;

internal sealed class LabWorkspaceTestsTemporaryWorkspace : IDisposable
{
    public LabWorkspaceTestsTemporaryWorkspace()
    {
        Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "kapilab-workspace-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path);
    }

    public string Path { get; }

    public void Dispose()
    {
        if (Directory.Exists(Path)) Directory.Delete(Path, recursive: true);
    }
}
