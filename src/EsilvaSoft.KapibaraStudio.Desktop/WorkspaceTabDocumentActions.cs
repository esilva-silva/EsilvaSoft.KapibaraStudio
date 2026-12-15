using Avalonia.Controls;
using Avalonia.Input.Platform;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

namespace EsilvaSoft.KapibaraStudio.Desktop;

internal sealed class WorkspaceTabDocumentActions(WorkspaceTabView view)
{
    private static string T(string key) => LocalizationViewModel.Current.Resolve(key);
    private static string F(string key, params object?[] args) => LocalizationViewModel.Current.Format(key, args);

    internal async Task CopySelectedDocumentAsync()
    {
        if (view.DataContext is not WorkspaceTabViewModel { SelectedDocument: not null } tab) return;
        try { if (TopLevel.GetTopLevel(view)?.Clipboard is { } clipboard) await clipboard.SetTextAsync(tab.SelectedDocument.DisplayJson); }
        catch (Exception ex) { tab.Messages = F("copyFailed", ex.Message); }
    }
    internal void OpenSelectedDocument()
    {
        if (view.DataContext is WorkspaceTabViewModel { SelectedDocument: not null } tab && TopLevel.GetTopLevel(view) is MainWindow { WorkspaceModel: { } workspace })
            workspace.OpenDocumentInEditor(tab, tab.SelectedDocument.DisplayJson);
    }
    internal async Task MutateDocumentAsync(object? sender)
    {
        if (view.DataContext is not WorkspaceTabViewModel tab || TopLevel.GetTopLevel(view) is not Window owner || sender is not Button { Tag: string operation }) return;
        try
        {
            using var model = await tab.CreateDocumentMutationAsync(operation);
            var operationLabel = operation switch { "Inserir" => T("insert"), "Editar" => T("edit"), "Excluir" => T("remove"), _ => operation };
            var window = new DocumentMutationWindow { DataContext = model, Title = F("documentMutationTitle", operationLabel) };
            await window.ShowDialog(owner);
            if (model.Succeeded) tab.Messages = model.Status;
        }
        catch (Exception ex) { tab.Messages = DesktopOperationErrorMessages.Describe(ex); }
    }
}
