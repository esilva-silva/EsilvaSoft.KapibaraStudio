using System.Text;
using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Infrastructure.LocalAi;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;
using EsilvaSoft.KapibaraStudio.Testing;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class MemoryModelFiles : ILocalModelFileAccess
{
    private readonly Dictionary<string, (byte[] Content, long Length)> _files = new(StringComparer.Ordinal);
    public string Root { get; } = SyntheticPaths.Combine("memory-models", "model");
    public List<string> Opened { get; } = [];
    public List<MemoryStream> Streams { get; } = [];
    public string? FailRead { get; set; }
    public void Add(string name, string content, long? length = null)
    {
        var bytes = Encoding.UTF8.GetBytes(content);
        _files[Path.Combine(Root, name)] = (bytes, length ?? bytes.Length);
    }
    public bool DirectoryExists(string path) => path == Root;
    public IReadOnlyList<string> EnumerateDirectories(string path) => throw new InvalidOperationException();
    public string NormalizeDirectoryPath(string path) => path;
    public string GetDirectoryName(string path) => Path.GetFileName(path);
    public bool FileExists(string path) => _files.ContainsKey(path);
    public long GetFileLength(string path) => _files[path].Length;
    public IReadOnlyList<(string Path, long Length)> EnumerateTopLevelFiles(string path) =>
        _files.Select(file => (file.Key, file.Value.Length)).ToArray();
    public Stream OpenRead(string path)
    {
        Opened.Add(path);
        if (path == FailRead) throw new IOException("Injected read failure.");
        var stream = new MemoryStream(_files[path].Content, writable: false);
        Streams.Add(stream);
        return stream;
    }
}
