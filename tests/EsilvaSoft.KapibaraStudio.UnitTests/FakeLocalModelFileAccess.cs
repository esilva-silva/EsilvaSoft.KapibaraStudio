using EsilvaSoft.KapibaraStudio.Infrastructure.LocalAi;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;
using EsilvaSoft.KapibaraStudio.Application;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class FakeLocalModelFileAccess : ILocalModelFileAccess
{
    public string? EnumeratedDirectories { get; private set; }

    public bool DirectoryExists(string path) => path is "/models" or "/models/model-a" or "/models/.hidden";

    public IReadOnlyList<string> EnumerateDirectories(string path)
    {
        EnumeratedDirectories = path;
        return ["/models/model-a", "/models/.hidden"];
    }

    public string NormalizeDirectoryPath(string path) => path.TrimEnd('/');
    public string GetDirectoryName(string path) => path[(path.LastIndexOf('/') + 1)..];
    public bool FileExists(string path) => false;
    public long GetFileLength(string path) => throw new InvalidOperationException("A missing file has no length.");
    public IReadOnlyList<(string Path, long Length)> EnumerateTopLevelFiles(string path) => throw new InvalidOperationException("A missing config must stop validation.");
    public Stream OpenRead(string path) => throw new InvalidOperationException("A missing config must stop validation.");
}
