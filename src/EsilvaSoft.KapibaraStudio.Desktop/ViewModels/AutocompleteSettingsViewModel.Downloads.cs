using EsilvaSoft.KapibaraStudio.LocalAi.Core;
using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

public sealed partial class AutocompleteSettingsViewModel
{
    public ObservableCollection<RemoteModelOption> RemoteModels { get; } = [];
    private RemoteModelVariant[] _availableVariants = [];
    [ObservableProperty] private bool _showLegacyModels;

    partial void OnShowLegacyModelsChanged(bool value) => RefreshInstalledRemoteModels();

    public bool HasRemoteSource => _remote is not null;
    public bool HasSelectedRemoteModel => SelectedRemoteModel is not null;
    public bool HasRemoteModelDetails => RemoteModelDetails.Length > 0;
    public bool HasDownloadStatus => DownloadStatus.Length > 0;
    public string DownloadPercent => $"{DownloadProgress:F0}%";

    /// <summary>Card of the source model, falling back to the folder of the export.</summary>
    public Uri? SelectedRemoteModelCardUrl => SelectedRemoteModel?.Variant.BaseModelUrl ?? SelectedRemoteModel?.Variant.PageUrl;

    public string RemoteSourceNotice => _remote is null ? ""
        : F("remoteSourceNotice", string.Join(", ", _remote.RepositoryUrls.Select(url => url.AbsolutePath.Trim('/'))));

    public string RemoteModelDetails => SelectedRemoteModel is not { } option ? ""
        : !option.Variant.IsInstallable ? F("remoteModelLicense", option.Variant.License ?? T("licenseNotProvided"))
        : F("remoteModelDetails", option.Variant.License ?? T("licenseNotProvided"), option.IsInstalled ? T("alreadyInstalledAt") : T("installsAt"))
          + Path.Combine(EffectiveModelDirectory, option.Variant.FolderName)
          + (option.VersionDetail.Length == 0 ? "" : Environment.NewLine + option.VersionDetail);

    [ObservableProperty, NotifyPropertyChangedFor(nameof(RemoteModelDetails), nameof(HasRemoteModelDetails), nameof(HasSelectedRemoteModel), nameof(SelectedRemoteModelCardUrl))]
    [NotifyCanExecuteChangedFor(nameof(DownloadModelCommand))]
    private RemoteModelOption? _selectedRemoteModel;
    [ObservableProperty] private string _remoteModelsPlaceholder = T("remoteModelsNotLoaded");
    [ObservableProperty, NotifyCanExecuteChangedFor(nameof(DownloadModelCommand))] private bool _isDownloadingModel;
    [ObservableProperty, NotifyPropertyChangedFor(nameof(DownloadPercent))] private double _downloadProgress;
    [ObservableProperty, NotifyPropertyChangedFor(nameof(HasDownloadStatus))] private string _downloadStatus = "";

    partial void OnModelDirectoryChanged(string value) => RefreshInstalledRemoteModels();

    /// <summary>Fetches the published list the first time the window opens; later openings only recheck what is installed.</summary>
    public Task LoadRemoteModelsIfNeededAsync()
    {
        if (_remote is null || IsDownloadingModel) return Task.CompletedTask;
        if (RemoteModels.Count == 0) return LoadRemoteModelsCommand.ExecuteAsync(null);
        RefreshInstalledRemoteModels();
        return Task.CompletedTask;
    }

    /// <summary>Creates the effective models directory when missing, so the file manager can open it.</summary>
    public string? EnsureModelsDirectory()
    {
        var directory = EffectiveModelDirectory;
        if (directory.Length == 0)
        {
            OperationStatus = T("modelsDirectoryUndefined");
            return null;
        }
        try { return directories?.EnsureExists(directory) ?? throw new NotSupportedException("Model directory service is unavailable."); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            OperationStatus = F("createDirectoryFailed", directory, ex.Message);
            return null;
        }
    }

    /// <summary>Captures the effective directory, creates it through the directory port, then opens that exact target.</summary>
    public async Task OpenModelsDirectoryAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (directoryLauncher is null)
        {
            OperationStatus = F("createDirectoryFailed", EffectiveModelDirectory, T("openFailed"));
            return;
        }
        if (EnsureModelsDirectory() is not { } directory) return;
        try
        {
            if (!await directoryLauncher.OpenAsync(directory, cancellationToken))
                OperationStatus = F("createDirectoryFailed", directory, "");
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
        catch (Exception ex) { OperationStatus = F("createDirectoryFailed", directory, ex.Message); }
    }

    internal static string FormatSize(long bytes) => bytes >= 1_000_000_000
        ? string.Create(CultureInfo.CurrentCulture, $"{bytes / 1_000_000_000d:0.##} GB")
        : string.Create(CultureInfo.CurrentCulture, $"{Math.Max(1, Math.Round(bytes / 1_000_000d)):0} MB");

    [RelayCommand]
    private async Task LoadRemoteModelsAsync(CancellationToken cancellationToken)
    {
        if (_remote is null) return;
        RemoteModelsPlaceholder = T("remoteModelsLoading");
        try
        {
            var variants = await _remote.ListAsync(cancellationToken);
            ShowRemoteModels(variants, SelectedRemoteModel?.Variant);
            RemoteModelsPlaceholder = variants.Count == 0 ? T("remoteModelsNone") : T("remoteModelsChoose");
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { RemoteModelsPlaceholder = T("remoteModelsNotLoaded"); }
        catch (Exception) { RemoteModelsPlaceholder = T("remoteModelsUnavailable"); }
    }

    private bool CanDownloadModel() => _remote is not null && SelectedRemoteModel is { IsInstalled: false, Variant.IsInstallable: true } && !IsDownloadingModel;

    [RelayCommand(CanExecute = nameof(CanDownloadModel), IncludeCancelCommand = true)]
    private async Task DownloadModelAsync(CancellationToken cancellationToken)
    {
        if (_remote is not { } remote || SelectedRemoteModel is not { IsInstalled: false, Variant.IsInstallable: true } option || IsDownloadingModel) return;
        var variant = option.Variant;
        var directory = EffectiveModelDirectory;
        IsDownloadingModel = true;
        DownloadProgress = 0;
        DownloadStatus = F("downloadModelTo", variant.Title, directory);
        using var operation = _operations?.Begin(F("downloadModelTo", variant.Title, directory), ApplicationOperationPriority.Normal, canCancel: true, cancellationToken);
        var token = operation?.Token ?? cancellationToken;
        var progress = new Progress<RemoteModelProgress>(update =>
        {
            if (!IsDownloadingModel) return;
            DownloadProgress = update.TotalBytes > 0 ? Math.Clamp(100d * update.CompletedBytes / update.TotalBytes, 0, 100) : 0;
            DownloadStatus = F("downloadModelProgress", variant.Title, FormatSize(update.CompletedBytes), FormatSize(update.TotalBytes));
            operation?.Report(update.CompletedBytes, update.TotalBytes);
        });
        try
        {
            // Hashing gigabytes stays off the UI thread; Progress<T> marshals updates back.
            var path = await Task.Run(() => remote.DownloadAsync(variant, directory, progress, token), CancellationToken.None);
            operation?.Complete(ApplicationOperationStatus.Success, F("modelDownloadedOperation", variant.Title));
            IsDownloadingModel = false;
            DownloadProgress = 100;
            await RefreshModelsCommand.ExecuteAsync(null);
            if (variant.RequiresUnsupportedRuntime)
            {
                DownloadStatus = F("modelDownloadedRuntimePending", variant.Title, path);
            }
            else if (SnapdragonModelPublications.Matches(variant))
            {
                DownloadStatus = F("modelDownloadedSnapdragonReady", variant.Title, path);
            }
            else if (Models.FirstOrDefault(model => !model.IsExternal && string.Equals(model.Reference, variant.FolderName, PathComparison)) is { } installed)
            {
                SelectedModelOption = installed;
                DownloadStatus = F("modelInstalledSave", variant.Title, path);
            }
            // A package that serves only the agent never enters the autocomplete list: it becomes the agent model instead.
            else if (AgentModels.FirstOrDefault(model => model.Model is not null && string.Equals(model.Reference, variant.FolderName, PathComparison)) is { } agent)
            {
                ChatModel = agent.Reference;
                DownloadStatus = F("agentModelInstalledSave", variant.Title, path);
            }
            else DownloadStatus = F("modelCatalogMissed", path);
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            operation?.Complete(ApplicationOperationStatus.Cancelled, T("modelDownloadCancelled"));
            DownloadStatus = T("downloadCancelledResume");
        }
        catch (Exception ex)
        {
            operation?.Complete(ApplicationOperationStatus.Error, F("modelNotDownloaded", ex.Message));
            DownloadStatus = F("downloadIncomplete", ex.Message);
        }
        finally
        {
            IsDownloadingModel = false;
            RefreshInstalledRemoteModels();
        }
    }

    private void RefreshInstalledRemoteModels()
    {
        if (_availableVariants.Length > 0) ShowRemoteModels(_availableVariants, SelectedRemoteModel?.Variant);
    }

    private void ShowRemoteModels(IEnumerable<RemoteModelVariant> variants, RemoteModelVariant? selected)
    {
        var directory = EffectiveModelDirectory;
        // Only a completed detection that found no usable GPU marks GPU exports; an unknown state never warns.
        var gpuMissing = _hardware.Count > 0 && !_hardware.Any(device => device.Kind == AiAccelerationMode.Gpu && device.IsAvailable);
        _availableVariants = variants.ToArray();
        var options = _availableVariants.Where(variant => ShowLegacyModels || variant.Identity?.Legacy != true || IsInstalled(directory, variant))
            .OrderBy(variant => variant.Identity?.Legacy == true).Select(variant =>
        {
            var previous = Models.Concat(AgentModels).OrderByDescending(item => item.Model?.Metadata?.Version == variant.ReleaseVersion)
                .ThenByDescending(item => string.Equals(item.Reference, variant.FolderName, PathComparison))
                .FirstOrDefault(item => !item.IsExternal &&
                (string.Equals(item.Reference, variant.FolderName, PathComparison) ||
                 variant.Identity is { } model && item.Identity == model &&
                 (item.Reference.EndsWith("-ONNX-" + variant.Variant, PathComparison) ||
                  item.Reference.EndsWith("-ONNX-" + variant.Variant + "-v" + variant.ReleaseVersion, PathComparison))));
            var version = previous?.Model?.Metadata?.Version;
            if (previous is not null && version is not null && version == variant.ReleaseVersion)
                variant = variant with { FolderName = previous.Reference };
            if (variant.ReleaseVersion is { } available && KapiCatalog.IsUpdate(version, available)
                && previous is not null && string.Equals(previous.Reference, variant.FolderName, PathComparison))
                variant = variant with { FolderName = variant.FolderName + "-v" + available };
            return new RemoteModelOption(variant, IsInstalled(directory, variant),
                gpuMissing && variant.Flavor?.Hardware == AiAccelerationMode.Gpu, version);
        }).ToArray();
        RemoteModels.Clear();
        foreach (var option in options) RemoteModels.Add(option);
        SelectedRemoteModel = options.FirstOrDefault(option => selected is not null && option.Variant.FolderName == selected.FolderName)
            ?? options.FirstOrDefault(option => option.Variant.IsInstallable && !option.IsInstalled && !option.HardwareMissing && option.Identity?.Legacy != true)
            ?? options.FirstOrDefault(option => option.Variant.IsInstallable) ?? options.FirstOrDefault();
    }

    private bool IsInstalled(string directory, RemoteModelVariant variant)
    {
        if (directory.Length == 0 || !variant.IsInstallable) return false;
        try { return directories?.Exists(Path.Combine(directory, variant.FolderName)) == true; }
        catch (ArgumentException) { return false; }
    }
}
