using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Infrastructure;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Testing;
using MongoDB.Driver;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class InMemoryExportFiles : IMongoDatabaseExportFileAccess
{
    public Dictionary<string, string> Text { get; } = new(StringComparer.Ordinal);
    public string NormalizedPath { get; init; } = SyntheticPaths.Combine("exports");
    public string? PathToNormalize { get; private set; }
    public string? DirectoryToCheck { get; private set; }

    public string NormalizePath(string path)
    {
        PathToNormalize = path;
        return NormalizedPath;
    }
    public string CreateExportDirectory(string directoryName) => throw new NotSupportedException();
    public bool DirectoryExists(string path)
    {
        DirectoryToCheck = path;
        return false;
    }
    public bool FileExists(string path) => Text.ContainsKey(path);
    public Stream CreateNewFile(string path) => throw new NotSupportedException();
    public Task WriteAllTextAsync(string path, string content, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public Task<string> ReadAllTextAsync(string path, CancellationToken cancellationToken = default) =>
        Text.TryGetValue(path, out var text) ? Task.FromResult(text) : Task.FromException<string>(new FileNotFoundException(path));
}
