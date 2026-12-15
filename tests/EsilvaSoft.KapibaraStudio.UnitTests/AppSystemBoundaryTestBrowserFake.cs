using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Desktop;
using EsilvaSoft.KapibaraStudio.Desktop.Agents;
using Microsoft.Extensions.DependencyInjection;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class AppSystemBoundaryTestBrowserFake : IExternalUriLauncher
{
    public int Calls { get; private set; }
    public Uri? Destination { get; private set; }
    public CancellationToken Token { get; private set; }
    public List<string>? Steps { get; init; }
    public Exception? Failure { get; init; }
    public TaskCompletionSource? Pending { get; init; }
    public TaskCompletionSource Started { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public Task OpenAsync(Uri uri, CancellationToken cancellationToken = default)
    {
        Calls++;
        Destination = uri;
        Token = cancellationToken;
        Steps?.Add("browser");
        Started.TrySetResult();
        cancellationToken.ThrowIfCancellationRequested();
        return Failure is { } failure ? Task.FromException(failure)
            : Pending?.Task.WaitAsync(cancellationToken) ?? Task.CompletedTask;
    }
}
