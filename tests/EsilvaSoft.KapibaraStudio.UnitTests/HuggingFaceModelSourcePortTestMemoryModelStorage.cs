using EsilvaSoft.KapibaraStudio.Infrastructure.LocalAi;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;
using System.Net;
using System.Text;
using System.Text.Json;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class HuggingFaceModelSourcePortTestMemoryModelStorage : IRemoteModelStorage
{
    private readonly HashSet<string> _directories = new(StringComparer.Ordinal) { "/", "/models" };
    public Dictionary<string, byte[]> Files { get; } = new(StringComparer.Ordinal);
    public long? AvailableBytes { get; init; } = 1_000_000;
    public int FileOperationCount { get; private set; }

    public string GetFullPath(string path) => Normalize(path);
    public string Combine(params string[] paths) => Normalize(string.Join('/', paths.Where(path => path.Length > 0)));
    public string? GetDirectoryName(string path)
    {
        var normalized = Normalize(path);
        var index = normalized.LastIndexOf('/');
        return index <= 0 ? "/" : normalized[..index];
    }
    public bool DirectoryExists(string path) => _directories.Contains(Normalize(path));
    public void CreateDirectory(string path)
    {
        var normalized = Normalize(path);
        var parent = GetDirectoryName(normalized);
        if (parent is not null && !_directories.Contains(parent)) CreateDirectory(parent);
        _directories.Add(normalized);
    }
    public void MoveDirectory(string source, string destination)
    {
        source = Normalize(source);
        destination = Normalize(destination);
        if (_directories.Contains(destination)) throw new IOException("Destination exists.");
        foreach (var item in _directories.Where(item => item == source || item.StartsWith(source + "/", StringComparison.Ordinal)).ToArray())
        {
            _directories.Remove(item);
            _directories.Add(destination + item[source.Length..]);
        }
        foreach (var item in Files.Keys.Where(item => item.StartsWith(source + "/", StringComparison.Ordinal)).ToArray())
        {
            Files[destination + item[source.Length..]] = Files[item];
            Files.Remove(item);
        }
        FileOperationCount++;
    }
    public bool FileExists(string path) => Files.ContainsKey(Normalize(path));
    public long GetFileLength(string path) => Files[Normalize(path)].LongLength;
    public IReadOnlyList<string> EnumerateFiles(string path, string pattern, bool recursive) =>
        Files.Keys.Where(file => file.StartsWith(Normalize(path) + "/", StringComparison.Ordinal)).ToArray();
    public Stream OpenRead(string path)
    {
        FileOperationCount++;
        return new MemoryStream(Files[Normalize(path)], writable: false);
    }
    public Stream OpenWrite(string path)
    {
        FileOperationCount++;
        return new HuggingFaceModelSourcePortTestMemoryModelStorageSavingStream(bytes => Files[Normalize(path)] = bytes);
    }
    public void DeleteFile(string path) { FileOperationCount++; Files.Remove(Normalize(path)); }
    public void MoveFile(string source, string destination)
    {
        source = Normalize(source);
        destination = Normalize(destination);
        Files[destination] = Files[source];
        Files.Remove(source);
        FileOperationCount++;
    }
    public long? GetAvailableFreeSpace(string path) => AvailableBytes;
    public string ReadText(string path) => Encoding.ASCII.GetString(Files[Normalize(path)]);

    private static string Normalize(string path)
    {
        var parts = new List<string>();
        foreach (var part in path.Replace('\\', '/').Split('/'))
        {
            if (part.Length == 0 || part == ".") continue;
            if (part == "..") { if (parts.Count > 0) parts.RemoveAt(parts.Count - 1); continue; }
            parts.Add(part);
        }
        return "/" + string.Join('/', parts);
    }
}
