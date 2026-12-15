using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Desktop;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests;


internal sealed class ControlledAppUpdates : IAppUpdateService
{
    public static readonly AppUpdateRelease NewRelease = new(AppVersion.Parse("0.6.0"), "v0.6.0", "EsilvaSoft.KapibaraStudio-0.6.0-win-x64.zip",
        new Uri("https://example.test/package.zip"), 100, new string('a', 64), new Uri("https://example.test/releases/v0.6.0"), null);
    public AppUpdateAvailability Availability { get; init; } = AppUpdateAvailability.Supported;
    public AppVersion CurrentVersion { get; } = AppVersion.Parse("0.5.0");
    public string Rid { get; init; } = "win-x64";
    public LinuxPackageManager? PackageManager { get; init; }
    public AppUpdateRelease? Release { get; set; }
    public StagedAppUpdate? Staged { get; set; }
    public TaskCompletionSource Gate { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public int Downloads { get; private set; }
    public StagedAppUpdate? GetStagedUpdate() => Staged;
    public Task<AppUpdateRelease?> CheckAsync(CancellationToken cancellationToken) => Task.FromResult(Release);

    public async Task<StagedAppUpdate> DownloadAsync(AppUpdateRelease release, ApplicationOperationScope operation)
    {
        operation.Report(42, 100);
        await Gate.Task.WaitAsync(operation.Token);
        Downloads++;
        return Staged = new StagedAppUpdate(release.Version, null);
    }
}
