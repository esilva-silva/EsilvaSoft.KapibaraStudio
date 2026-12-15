using System.Text;
using EsilvaSoft.KapibaraStudio.Infrastructure.LocalAi;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class OneFile(string json) : ILocalModelFileAccess
{
    private readonly byte[] _bytes = Encoding.UTF8.GetBytes(json);
    public bool DirectoryExists(string path) => true;
    public IReadOnlyList<string> EnumerateDirectories(string path) => [];
    public string NormalizeDirectoryPath(string path) => path;
    public string GetDirectoryName(string path) => Path.GetDirectoryName(path) ?? "";
    public bool FileExists(string path) => Path.GetFileName(path) == LocalModelMetadata.FileName;
    public long GetFileLength(string path) => _bytes.Length;
    public IReadOnlyList<(string Path, long Length)> EnumerateTopLevelFiles(string path) => [];
    public Stream OpenRead(string path) => new MemoryStream(_bytes, writable: false);
}
