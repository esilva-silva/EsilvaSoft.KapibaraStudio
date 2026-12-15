using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class AppUpdateRecordingStorage : IAppUpdateStorage
{
    public AppUpdateRecordingStaging Session { get; init; } = new();
    public Func<AppUpdateInstallation, AppUpdateRecordingStaging>? SessionForInstallation { get; init; }
    public AppUpdateInstallation? Installation { get; private set; }
    public AppUpdateRelease? Release { get; private set; }
    public Exception? BeginFailure { get; init; }
    public StagedAppUpdate? Pending { get; init; }
    public List<AppUpdateInstallation> PendingReads { get; } = [];

    public StagedAppUpdate? GetStagedUpdate(AppUpdateInstallation installation)
    {
        PendingReads.Add(installation);
        return Pending;
    }

    public IAppUpdateStaging BeginStaging(AppUpdateInstallation installation, AppUpdateRelease release, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (BeginFailure is { } failure) throw failure;
        Installation = installation;
        Release = release;
        return SessionForInstallation?.Invoke(installation) ?? Session;
    }
}
