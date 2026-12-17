using EsilvaSoft.KapibaraStudio.Infrastructure.LocalAi;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;
using EsilvaSoft.KapibaraStudio.Infrastructure;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;
using EsilvaSoft.KapibaraStudio.Testing;
using System.Text.Json;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class AgentDownloadFake(string folder) : IRemoteModelSource
{
    // Ocean Classic has no pinned revision since 0.16.0; the fake keeps its former tag commit.
    private const string FakeRevision = "0e6ca091c19024cdb9b0c3a380b5655c0d056ae6";
    public int Downloads { get; private set; }
    public IReadOnlyList<Uri> RepositoryUrls => [new("https://huggingface.co/" + AgentModelPublications.Repository)];
    public Task<IReadOnlyList<RemoteModelVariant>> ListAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<RemoteModelVariant>>(
        [
            new(AgentModelPublications.Repository, FakeRevision, AgentModelPublications.Folder, folder, 9, "apache-2.0",
                new("https://huggingface.co/" + AgentModelPublications.Repository), []) { Family = "KapiCoder-Mongo-Agent" }
        ]);
    public Task<string> DownloadAsync(RemoteModelVariant variant, string directory, IProgress<RemoteModelProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        Downloads++;
        return Task.FromResult(Path.Combine(directory, variant.FolderName));
    }
}
