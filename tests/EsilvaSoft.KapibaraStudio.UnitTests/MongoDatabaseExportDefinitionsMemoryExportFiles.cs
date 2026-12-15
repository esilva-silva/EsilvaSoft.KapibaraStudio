using System.Reflection;
using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Infrastructure;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Driver;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class MongoDatabaseExportDefinitionsMemoryExportFiles : IMongoDatabaseExportFileAccess
{
    private readonly Dictionary<string, byte[]> _files = new(StringComparer.Ordinal);
    public Dictionary<string, string> Text { get; } = new(StringComparer.Ordinal);
    public int DirectoryCreateCount { get; private set; }

    public string NormalizePath(string path) => path;

    public string CreateExportDirectory(string directoryName)
    {
        DirectoryCreateCount++;
        return Path.Combine("C:\\export", directoryName);
    }

    public bool DirectoryExists(string path) => true;
    public bool FileExists(string path) => _files.ContainsKey(path) || Text.ContainsKey(path);

    public Stream CreateNewFile(string path) => new MongoDatabaseExportDefinitionsMemoryExportFilesCommitStream(bytes => _files[path] = bytes);

    public Task WriteAllTextAsync(string path, string content, CancellationToken cancellationToken = default)
    {
        Text[path] = content;
        return Task.CompletedTask;
    }

    public Task<string> ReadAllTextAsync(string path, CancellationToken cancellationToken = default) =>
        Task.FromResult(Text[path]);


}
