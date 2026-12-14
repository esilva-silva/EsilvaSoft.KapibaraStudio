using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

namespace EsilvaSoft.KapibaraStudio.Desktop;

public partial class ModelsPage : UserControl
{
    public ModelsPage() => InitializeComponent();

    private async void ChooseModelsDirectory(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not AutocompleteSettingsViewModel model) return;
        try
        {
            var folders = await TopLevel.GetTopLevel(this)!.StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions { Title = LocalizationViewModel.Current.Resolve("modelDirectoryPicker"), AllowMultiple = false });
            if (folders.Count == 0 || folders[0].TryGetLocalPath() is not { } path) return;
            model.ModelDirectory = path;
            await model.RefreshModelsCommand.ExecuteAsync(null);
        }
        catch (Exception) { model.OperationStatus = LocalizationViewModel.Current.Resolve("openFailed") + ": " + LocalizationViewModel.Current.Resolve("modelsDirectoryUndefined"); }
    }

    private async void ChooseExternalModel(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not AutocompleteSettingsViewModel model) return;
        try
        {
            var folders = await TopLevel.GetTopLevel(this)!.StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions { Title = LocalizationViewModel.Current.Resolve("onnxModelFolderPicker"), AllowMultiple = false });
            if (folders.Count > 0 && folders[0].TryGetLocalPath() is { } path) await model.SelectExternalModelAsync(path);
        }
        catch (Exception) { model.OperationStatus = LocalizationViewModel.Current.Resolve("openFailed") + ": " + LocalizationViewModel.Current.Resolve("modelsDirectoryUndefined"); }
    }

    private async void OpenModelsDirectory(object? sender, RoutedEventArgs e)
    {
        if (DataContext is AutocompleteSettingsViewModel model) await model.OpenModelsDirectoryAsync();
    }

}
