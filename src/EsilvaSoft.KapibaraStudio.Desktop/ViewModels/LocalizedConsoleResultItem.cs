using CommunityToolkit.Mvvm.ComponentModel;
using EsilvaSoft.KapibaraStudio.Core;
using System.Globalization;

namespace EsilvaSoft.KapibaraStudio.Desktop.ViewModels;


public sealed class LocalizedConsoleResultItem(ConsoleResultSet result) : ObservableObject
{
    public ConsoleResultSet Result { get; } = result;
    public string DisplayText => LocalizationViewModel.Current.Format("consoleResultItem",
        Result.Number, Result.SourceProfile?.Name ?? "", Result.Database,
        Result.Collection is null ? "" : "." + Result.Collection,
        Result.Documents?.Count ?? 0,
        Result.IsTruncated ? LocalizationViewModel.Current.Resolve("truncatedSuffix") : "");

    public void RefreshLanguage() => OnPropertyChanged(nameof(DisplayText));
}
