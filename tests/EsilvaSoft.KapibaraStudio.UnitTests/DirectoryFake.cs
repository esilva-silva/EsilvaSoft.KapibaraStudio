using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class DirectoryFake : IModelDirectoryService
{
    public string Destination { get; init; } = "models";
    public Exception? Failure { get; init; }
    public string? Created { get; private set; }
    public HashSet<string> Existing { get; } = [];
    public List<string> Probed { get; } = [];
    public bool Exists(string path) { Probed.Add(path); return Existing.Contains(path); }
    public string EnsureExists(string path)
    {
        Created = path;
        if (Failure is { } failure) throw failure;
        return Destination;
    }
}
