using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Infrastructure;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class MemoryManifestFiles(string manifest) : IMongoDatabaseExportFileAccess, IStreamingMongoDatabaseExportFileAccess
{
    public string NormalizePath(string path) => path;
    public string CreateExportDirectory(string directoryName) => throw new NotSupportedException();
    public bool DirectoryExists(string path) => true;
    public bool FileExists(string path) => path.EndsWith("manifest.json", StringComparison.Ordinal);
    public Stream CreateNewFile(string path) => throw new NotSupportedException();
    public Task WriteAllTextAsync(string path, string content, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public Task<string> ReadAllTextAsync(string path, CancellationToken cancellationToken = default) => Task.FromResult(manifest);
    public Stream OpenRead(string path) => new MemoryStream(System.Text.Encoding.UTF8.GetBytes(manifest));
}
