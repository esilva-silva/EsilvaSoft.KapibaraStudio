namespace EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

internal sealed record PreferencesPageIndexEntry(PreferencesSection Id, string Group, string Title, string Hint, params string[] Settings);
