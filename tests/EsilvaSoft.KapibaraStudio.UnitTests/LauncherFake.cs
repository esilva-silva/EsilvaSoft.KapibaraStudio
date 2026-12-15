using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class LauncherFake : ILocalDirectoryLauncher
{
    public string? Target { get; private set; }
    public int Calls { get; private set; }
    public bool Accepted { get; init; } = true;
    public Exception? Failure { get; init; }
    public TaskCompletionSource<bool>? Pending { get; init; }

    public Task<bool> OpenAsync(string directory, CancellationToken cancellationToken = default)
    {
        Calls++;
        Target = directory;
        cancellationToken.ThrowIfCancellationRequested();
        return Failure is { } failure ? Task.FromException<bool>(failure)
            : Pending?.Task.WaitAsync(cancellationToken) ?? Task.FromResult(Accepted);
    }
}
