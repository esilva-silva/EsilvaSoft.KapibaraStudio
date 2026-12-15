using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.Application;

/// <summary>Owns the disk lifecycle of update packages, pending state and replacement.</summary>
public interface IAppUpdateStorage
{
    StagedAppUpdate? GetStagedUpdate(AppUpdateInstallation installation);
    IAppUpdateStaging BeginStaging(AppUpdateInstallation installation, AppUpdateRelease release, CancellationToken cancellationToken);
}
