using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.Application;

/// <summary>
/// Installation coordinates captured before staging or replacing an update. <paramref name="PackageManager"/> is set
/// only for <see cref="AppUpdateAvailability.PackageManaged"/>.
/// </summary>
public record AppUpdateInstallation(AppUpdateAvailability Availability, AppVersion CurrentVersion, string Rid,
    string TargetDirectory, string ExecutableName, string UpdatesDirectory, LinuxPackageManager? PackageManager = null);
