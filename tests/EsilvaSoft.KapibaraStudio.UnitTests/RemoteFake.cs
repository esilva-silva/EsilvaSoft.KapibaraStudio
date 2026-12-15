using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class RemoteFake : IRemoteModelSource
{
    public IReadOnlyList<Uri> RepositoryUrls => [];
    public Task<IReadOnlyList<RemoteModelVariant>> ListAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<RemoteModelVariant>>([new("fixture", "revision", "CPU", "model", 1, "MIT", new("https://example.invalid/model"), [])]);
    public Task<string> DownloadAsync(RemoteModelVariant variant, string directory, IProgress<RemoteModelProgress>? progress = null,
        CancellationToken cancellationToken = default) => throw new InvalidOperationException("Download is outside this scenario.");
}
