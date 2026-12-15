using System.Diagnostics;
using System.Formats.Tar;
using System.IO.Compression;
using System.Reflection;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.SystemAdapters;

/// <summary>Disk adapter for exclusive, verified update staging and application lifecycle hooks.</summary>
public sealed class LocalAppUpdateStorage : IAppUpdateStorage
{
    public StagedAppUpdate? GetStagedUpdate(AppUpdateInstallation installation) =>
        installation.Availability == AppUpdateAvailability.Disabled || AppUpdateInstaller.ReadValidPending(installation) is not { } pending
            ? null : new StagedAppUpdate(AppVersion.Parse(pending.Version), pending.LastError);

    public IAppUpdateStaging BeginStaging(AppUpdateInstallation installation, AppUpdateRelease release, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(installation);
        ArgumentNullException.ThrowIfNull(release);
        cancellationToken.ThrowIfCancellationRequested();
        if (Path.GetFileName(release.AssetName) != release.AssetName || release.AssetName is "" or "." or ".."
            || release.AssetName.Contains('\\') || release.AssetName.Contains('/'))
            throw new InvalidDataException("O nome do pacote de atualização é inválido.");
        var lease = AppUpdateInstaller.AcquireStagingLease(installation.UpdatesDirectory);
        try { return new Staging(installation, release, lease); }
        catch { lease.Dispose(); throw; }
    }

    public static AppUpdateInstallation DetectInstallation(string updatesDirectory)
    {
        var processPath = Environment.ProcessPath;
        var informational = Assembly.GetEntryAssembly()?.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        var version = AppVersion.TryParse(informational, out var parsed) ? parsed : AppVersion.Parse("0.0.0-local");
        var rid = AppUpdateInstaller.CurrentRid();
        var (availability, packageManager) = AppUpdateInstaller.DetectMode(processPath, version, rid);
        return new(availability, version, rid ?? "",
            processPath is null ? AppContext.BaseDirectory : Path.GetDirectoryName(processPath)!,
            processPath is null ? "" : Path.GetFileName(processPath), updatesDirectory, packageManager);
    }

    /// <summary>Only a Supported installation replaces files; ManualOnly and PackageManaged leave the folder untouched.</summary>
    public static void ApplyPendingOnExit(AppUpdateInstallation installation, bool restart)
    {
        try
        {
            if (installation.Availability != AppUpdateAvailability.Supported) return;
            AppUpdateInstaller.ApplyPending(installation);
            if (restart)
                Process.Start(new ProcessStartInfo(Path.Combine(installation.TargetDirectory, installation.ExecutableName))
                    { UseShellExecute = false, WorkingDirectory = Environment.CurrentDirectory })?.Dispose();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.ComponentModel.Win32Exception or InvalidOperationException) { }
    }

    public static void CleanupAfterStart(AppUpdateInstallation installation)
    {
        try
        {
            if (installation.Availability == AppUpdateAvailability.Supported) AppUpdateInstaller.Cleanup(installation);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }
}
