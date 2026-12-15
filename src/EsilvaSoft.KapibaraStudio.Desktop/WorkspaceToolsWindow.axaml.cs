using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.LogicalTree;
using Avalonia.Platform.Storage;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

namespace EsilvaSoft.KapibaraStudio.Desktop;

public partial class WorkspaceToolsWindow : Window
{
    private MainWindowViewModel? _confirmationOwner;

    public WorkspaceToolsWindow()
    {
        InitializeComponent();
        Opened += (_, _) =>
        {
            if (DataContext is not MainWindowViewModel model) return;
            _confirmationOwner = model;
            model.ConfirmDestructiveChange = ShowConfirmationAsync;
        };
        Closed += (_, _) =>
        {
            if (_confirmationOwner is { } model && model.ConfirmDestructiveChange == ShowConfirmationAsync)
                model.ConfirmDestructiveChange = null;
            _confirmationOwner = null;
        };
    }

    // Escape closes like the title-bar button; the owner's Closing guard keeps the window open while an operation runs.
    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.Key == Key.Escape) { e.Handled = true; Close(); }
        base.OnKeyDown(e);
    }

    private async Task<bool> ShowConfirmationAsync(string message)
    {
        if (_confirmationOwner is not { } model || DataContext != model) return false;
        var localization = LocalizationViewModel.Current;
        var confirm = localization.Resolve("confirm");
        var choice = await Dialogs.ConfirmDestructiveAsync(this, localization.Resolve("confirmChange"), message, confirm, localization.Resolve("cancel"));
        return choice == confirm && _confirmationOwner == model && DataContext == model;
    }

    private async void ConfirmDestructive(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (DataContext is not MainWindowViewModel model || model != _confirmationOwner || sender is not Button { Tag: string command }) return;
        var action = command switch
        {
            "ReplaceDocumentCommand" => model.ReplaceDocumentCommand,
            "DeleteDocumentCommand" => model.DeleteDocumentCommand,
            "DropIndexCommand" => model.DropIndexCommand,
            _ => null
        };
        if (action is null || !action.CanExecute(null)) return;
        try { await action.ExecuteAsync(null); }
        catch (Exception ex) { model.StatusMessage = DesktopOperationErrorMessages.Describe(ex); }
    }

    public void SelectSection(string header)
    {
        var item = this.GetLogicalDescendants().OfType<TabItem>().FirstOrDefault(tab => tab.Header as string == header);
        if (item is null) return;
        foreach (var ancestor in item.GetLogicalAncestors().OfType<TabItem>().Reverse())
            if (ancestor.Parent is TabControl owner) owner.SelectedItem = ancestor;
        if (item.Parent is TabControl tabs) tabs.SelectedItem = item;
    }

    private async void SelectImportDirectory(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        var folders = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
        {
            AllowMultiple = false,
            Title = LocalizationViewModel.Current.Resolve("importMongoFolderTitle")
        });

        var path = folders.Count == 0 ? null : folders[0].Path.LocalPath;
        if (!string.IsNullOrWhiteSpace(path) && DataContext is MainWindowViewModel viewModel)
        {
            viewModel.ImportSourceDirectory = path;
        }
    }

    private async void SelectStandaloneImportFile(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (DataContext is not MainWindowViewModel viewModel) return;
        var profile = viewModel.SelectedProfile;
        var database = viewModel.SelectedDatabase;
        var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            AllowMultiple = false,
            Title = LocalizationViewModel.Current.Resolve("standaloneSourceFile"),
            FileTypeFilter =
            [
                new FilePickerFileType("JSON array") { Patterns = ["*.json"] },
                new FilePickerFileType("NDJSON") { Patterns = ["*.ndjson"] },
                new FilePickerFileType("CSV") { Patterns = ["*.csv"] }
            ]
        });
        var path = files.Count == 0 ? null : files[0].Path.LocalPath;
        if (!string.IsNullOrWhiteSpace(path)
            && ReferenceEquals(profile, viewModel.SelectedProfile)
            && string.Equals(database, viewModel.SelectedDatabase, StringComparison.Ordinal))
            viewModel.StandaloneSourceFile = path;
    }
}
