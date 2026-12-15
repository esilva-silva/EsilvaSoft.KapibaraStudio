using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Infrastructure;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Driver;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class MongoDatabaseExportImportMemoryExportFiles : IMongoDatabaseExportFileAccess, IStreamingMongoDatabaseExportFileAccess, IExportDirectoryCleanupAccess
{
    // In-memory paths, but fully qualified on the host OS: the service rejects non-absolute adapter paths.
    private static readonly string Root = OperatingSystem.IsWindows() ? @"C:\kapibara-export" : "/kapibara-export";
    private readonly HashSet<string> _directories = new(StringComparer.Ordinal);
    public Dictionary<string, string> Text { get; } = new(StringComparer.Ordinal);
    public int CollectionStreamOpenCount { get; private set; }
    public int CollectionReadAllCount { get; private set; }
    public IReadOnlyCollection<string> ExportDirectories => _directories.ToArray();
    public bool FailExportCleanup { get; init; }
    public Action<string, int>? OnOpenRead { get; set; }
    private readonly Dictionary<string, int> _streamOpenCounts = new(StringComparer.Ordinal);
    public string NormalizePath(string path) => path;
    public string CreateExportDirectory(string directoryName)
    {
        var directory = Path.Combine(Root, directoryName);
        _directories.Add(directory);
        return directory;
    }
    public string CreateLegacyDirectory(string name)
    {
        var directory = Path.Combine(Root, name);
        _directories.Add(directory);
        return directory;
    }
    public bool DirectoryExists(string path) => _directories.Contains(path);
    public void DeleteExportDirectory(string path)
    {
        if (FailExportCleanup) throw new IOException("Synthetic export cleanup failure.");
        _directories.Remove(path);
        foreach (var file in Text.Keys.Where(file => file.StartsWith(path + Path.DirectorySeparatorChar, StringComparison.Ordinal)
            || file.StartsWith(path + Path.AltDirectorySeparatorChar, StringComparison.Ordinal)).ToArray())
            Text.Remove(file);
    }
    public bool FileExists(string path) => Text.ContainsKey(path);
    public Stream CreateNewFile(string path) => new MongoDatabaseExportImportMemoryExportFilesCommitStream(value => Text[path] = value);
    public Task WriteAllTextAsync(string path, string content, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Text[path] = content;
        return Task.CompletedTask;
    }
    public Task<string> ReadAllTextAsync(string path, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (path.EndsWith(".extended.json", StringComparison.Ordinal)) CollectionReadAllCount++;
        return Text.TryGetValue(path, out var content)
            ? Task.FromResult(content)
            : Task.FromException<string>(new FileNotFoundException(path));
    }
    public Stream OpenRead(string path)
    {
        var openNumber = _streamOpenCounts.TryGetValue(path, out var count) ? count + 1 : 1;
        _streamOpenCounts[path] = openNumber;
        if (path.EndsWith(".extended.json", StringComparison.Ordinal)) CollectionStreamOpenCount++;
        OnOpenRead?.Invoke(path, openNumber);
        return Text.TryGetValue(path, out var content)
            ? new MemoryStream(Encoding.UTF8.GetBytes(content), writable: false)
            : throw new FileNotFoundException(path);
    }


}
