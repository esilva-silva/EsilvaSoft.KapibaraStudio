using CommunityToolkit.Mvvm.ComponentModel;

namespace EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

public sealed class WorkspaceThemeOption(string code, string translationKey) : ObservableObject
{
    public string Code { get; } = code;
    public string Label => LocalizationViewModel.Current.Resolve(translationKey);

    public override string ToString() => Label;

    internal void RefreshLanguage() => OnPropertyChanged(nameof(Label));
}
