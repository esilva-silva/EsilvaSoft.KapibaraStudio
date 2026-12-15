using System.Diagnostics;
using System.Reflection;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Infrastructure;
using EsilvaSoft.KapibaraStudio.SystemAdapters;
using MongoDB.Bson;
using MongoDB.Driver;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests;

internal sealed class ExportDirectoryCapturingFileAccess(LocalMongoDatabaseExportFileAccess inner)
    : IMongoDatabaseExportFileAccess
{
    public string? LastExportDirectory { get; private set; }

    public string NormalizePath(string path) => inner.NormalizePath(path);

    public string CreateExportDirectory(string directoryName)
    {
        var directory = inner.CreateExportDirectory(directoryName);
        LastExportDirectory = directory;
        return directory;
    }

    public bool DirectoryExists(string path) => inner.DirectoryExists(path);
    public bool FileExists(string path) => inner.FileExists(path);
    public Stream CreateNewFile(string path) => inner.CreateNewFile(path);
    public Task WriteAllTextAsync(string path, string content, CancellationToken cancellationToken = default) =>
        inner.WriteAllTextAsync(path, content, cancellationToken);
    public Task<string> ReadAllTextAsync(string path, CancellationToken cancellationToken = default) =>
        inner.ReadAllTextAsync(path, cancellationToken);
}
