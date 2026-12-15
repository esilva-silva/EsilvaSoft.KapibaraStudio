using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class SnapdragonProvisioningTestSource : IRemoteModelSource
{
    private int _active;
    public int MaximumActive { get; private set; }
    public int ListCalls { get; private set; }
    public List<string> Transfers { get; } = [];
    public Func<RemoteModelVariant, CancellationToken, Task<string>>? Transfer { get; init; }
    public IReadOnlyList<Uri> RepositoryUrls => [];
    public Task<IReadOnlyList<RemoteModelVariant>> ListAsync(CancellationToken cancellationToken) { ListCalls++; return Task.FromResult(SnapdragonProvisioningTests.Publications); }
    public async Task<string> DownloadAsync(RemoteModelVariant variant, string modelsDirectory, IProgress<RemoteModelProgress>? progress, CancellationToken cancellationToken)
    {
        Transfers.Add(variant.Repository);
        MaximumActive = Math.Max(MaximumActive, ++_active);
        try { progress?.Report(new(5, 10, "weights")); return Transfer is null ? "verified" : await Transfer(variant, cancellationToken); }
        finally { _active--; }
    }
}
