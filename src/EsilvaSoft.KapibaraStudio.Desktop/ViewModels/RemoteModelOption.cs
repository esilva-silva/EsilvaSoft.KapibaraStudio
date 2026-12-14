using EsilvaSoft.KapibaraStudio.LocalAi.Core;
using EsilvaSoft.KapibaraStudio.Core;
using CommunityToolkit.Mvvm.ComponentModel;

namespace EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

/// <summary>A downloadable variant; installed means a folder with its name already exists in the models directory.</summary>
public sealed class RemoteModelOption(RemoteModelVariant variant, bool isInstalled, bool hardwareMissing = false, string? installedVersion = null) : ObservableObject
{
    public KapiModel? Identity => Variant.Identity;
    public RemoteModelVariant Variant { get; } = variant;
    public bool IsInstalled { get; } = isInstalled;

    /// <summary>The variant needs a GPU and the runtime reported none available on this machine.</summary>
    public bool HardwareMissing { get; } = hardwareMissing;

    public string Title => Variant.Title + (Identity?.Legacy == true ? " — " + LocalizationViewModel.Current.Resolve("kapiLegacy") : "");
    public string VersionDetail
    {
        get
        {
            if (Variant.ReleaseVersion is not { } version) return "";
            var text = LocalizationViewModel.Current;
            var installed = installedVersion is null ? "" : $"{text.Resolve("installed")} {installedVersion} · ";
            var update = KapiCatalog.IsUpdate(installedVersion, version) ? " · " + text.Resolve("kapiUpdate") : "";
            return $"{installed}{text.Resolve("kapiAvailable")} {version} · ONNX{update} · {Variant.Revision}";
        }
    }

    public string Subtitle => string.Join(" · ", new[]
    {
        Variant.SizeBytes > 0 ? AutocompleteSettingsViewModel.FormatSize(Variant.SizeBytes) : null, Variant.HintKey is { Length: > 0 } key ? LocalizationViewModel.Current.Resolve(key) : Variant.Hint,
        HardwareMissing ? LocalizationViewModel.Current.Resolve("gpuNotDetected") : null, IsInstalled ? LocalizationViewModel.Current.Resolve("installed") : null
    }.Where(part => !string.IsNullOrEmpty(part)));

    public string Display => Title + (Variant.SizeBytes > 0 ? $" · {AutocompleteSettingsViewModel.FormatSize(Variant.SizeBytes)}" : "") + (IsInstalled ? " — " + LocalizationViewModel.Current.Resolve("installed") : "");
    public override string ToString() => Display;

    public void RefreshLanguage()
    {
        OnPropertyChanged(nameof(Title));
        OnPropertyChanged(nameof(Subtitle));
        OnPropertyChanged(nameof(Display));
    }
}
