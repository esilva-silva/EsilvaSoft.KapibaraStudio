using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Platform.Storage;
using AvaloniaEdit.Document;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Completion;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;
using EsilvaSoft.KapibaraStudio.Desktop.Agents;

namespace EsilvaSoft.KapibaraStudio.Desktop;

[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1001", Justification = "Avalonia controls release editor sessions on DetachedFromVisualTree and recreate them on attachment.")]
public partial class WorkspaceTabView : UserControl
{
    private readonly WorkspaceCompletionController _completion;
    private CompletionSession _completionSession = new();
    private InlineCompletionCoordinator _inlineCoordinator = new();
    /// <summary>Composição de IME publicada pelo cliente de texto do editor.</summary>
    internal bool ImeComposing { get; private set; }
    /// <summary>Latest inline request, including publication or rejection of its captured result.</summary>
    public Task InlineCompletionTask { get; private set; } = Task.CompletedTask;
    public bool DismissCompletion() => _completion.DismissCompletion();
    private readonly WorkspaceTabResultActions _results;
    private readonly WorkspaceTabDocumentActions _documents;
    private WorkspaceAgentBufferEditor? _agentBufferEditor;
    private static string T(string key) => LocalizationViewModel.Current.Resolve(key);
    private static string F(string key, params object?[] args) => LocalizationViewModel.Current.Format(key, args);
    public string? SelectedCode => CodeEditor.SelectedText;
    public string? ExecutionCode(bool partial)
    {
        if (!partial) return null;
        if (!string.IsNullOrEmpty(SelectedCode)) return SelectedCode;
        if (DataContext is WorkspaceTabViewModel { IsConsole: true } tab)
        {
            var statement = tab.GetConsoleStatement(CodeEditor.CaretIndex);
            return statement.Length == 0 ? T("noStatementAtCursor") : tab.Text.Substring(statement.Start, statement.Length);
        }
        return null;
    }
    internal TimeProvider AiCompletionClock { get => _completion.AiCompletionClock; set => _completion.AiCompletionClock = value; }

    /// <summary>Distinct, non-empty gesture texts joined by "/"; "atalho não configurado" when every one is unbound.</summary>
    internal static string JoinGestures(params string?[] gestures)
    {
        var distinct = gestures.Where(gesture => !string.IsNullOrEmpty(gesture)).Distinct().ToArray();
        return distinct.Length == 0 ? T("shortcutUnconfigured") : string.Join("/", distinct);
    }

    private void TraditionalCompletionSelectionChanged(object? sender, SelectionChangedEventArgs e) =>
        _completion.SelectionChanged();

    private void AcceptTraditionalCompletion(object? sender, RoutedEventArgs e)
    {
        if (_completion.AcceptTraditionalCompletion()) e.Handled = true;
    }

    /// <summary>XAML-bound entry point (Button.Click requires this exact delegate shape); always an explicit invocation.</summary>
    private void ShowTraditionalCompletionList(object? sender, RoutedEventArgs e) => _completion.ShowTraditionalCompletionList();

    public WorkspaceTabView()
    {
        _completion = new(this, () => _completionSession, () => _inlineCoordinator,
            value => ImeComposing = value, task => InlineCompletionTask = task);
        _results = new WorkspaceTabResultActions(this);
        _documents = new WorkspaceTabDocumentActions(this);
        InitializeComponent();
        _completion.InitializeAutocomplete();
        AttachedToVisualTree += (_, _) =>
        {
            _completionSession.Dispose(); _completionSession = new();
            _inlineCoordinator.Dispose(); _inlineCoordinator = new();
            _completion.Attach();
        };
        DetachedFromVisualTree += (_, _) =>
        {
            _completion.Detaching();
            _completionSession.Dispose(); _inlineCoordinator.Dispose();
            _completion.UnbindCompletionTab();
        };
        _results.Bind();
        DataContextChanged += (_, _) =>
        {
            // The agent chat reads the selection synchronously when the user reviews a send; the guard keeps a tab
            // whose view now shows another tab from reading someone else's selection.
            if (DataContext is WorkspaceTabViewModel shown)
            {
                _agentBufferEditor = new WorkspaceAgentBufferEditor(this, shown);
                shown.EditorSelectionProvider = () => ReferenceEquals(DataContext, shown) ? CodeEditor.SelectedText : null;
                shown.EditorBufferProvider = () => ReferenceEquals(DataContext, shown) ? _agentBufferEditor : null;
            }
            else _agentBufferEditor = null;
            if (DataContext is WorkspaceTabViewModel tab) tab.ConfirmConsoleWrite = async (request, token) =>
                await Avalonia.Threading.Dispatcher.UIThread.InvokeAsync(async () =>
                {
                    if (TopLevel.GetTopLevel(this) is not Window owner) return false;
                    return await Dialogs.ConfirmDestructiveCancelableAsync(owner, T("confirmConsoleWrite"), request.Context + "\n\n" + T("confirmSendOperation"), token, T("execute"), T("cancel")) == T("execute");
                });
        };
        DetachedFromVisualTree += (_, _) => { _completion.CancelTraditionalCompletion(); _formatCancellation?.Cancel(); };
        AttachedToVisualTree += (_, _) =>
        {
            if (TopLevel.GetTopLevel(this) is MainWindow { WorkspaceModel: { } vm })
            {
                SplitGrid.RowDefinitions[0].Height = new GridLength(vm.EditorRatio, GridUnitType.Star);
                SplitGrid.RowDefinitions[2].Height = new GridLength(1 - vm.EditorRatio, GridUnitType.Star);
            }
        };
    }

    /// <summary>Document menu currently open in the results panel (tree or JSON view).</summary>
    public ContextMenu? ResultDocumentMenu => _results.ResultDocumentMenu;

    /// <summary>Completes when the last result action finishes.</summary>
    public Task ResultActionTask => _results.ResultActionTask;

    private void CopySelectedResultJson(object? sender, RoutedEventArgs e) => _results.CopySelectedResultJson();
    private async void CopySelectedDocument(object? sender, RoutedEventArgs e) => await _documents.CopySelectedDocumentAsync();
    private void OpenSelectedDocument(object? sender, RoutedEventArgs e) => _documents.OpenSelectedDocument();
    private async void MutateDocument(object? sender, RoutedEventArgs e) => await _documents.MutateDocumentAsync(sender);

    private void SplitResized(object? sender, VectorEventArgs e)
    {
        var top = SplitGrid.RowDefinitions[0].ActualHeight;
        var bottom = SplitGrid.RowDefinitions[2].ActualHeight;
        if (top + bottom > 0 && TopLevel.GetTopLevel(this) is MainWindow { WorkspaceModel: { } vm }) vm.EditorRatio = top / (top + bottom);
    }
    private CancellationTokenSource? _formatCancellation;
    private CancellationTokenSource? _validationCancellation;
    public Task ValidationTask { get; private set; } = Task.CompletedTask;
    private async void ValidateCode(object? sender, RoutedEventArgs e) { ValidationTask = ValidateCoreAsync(); await ValidationTask; }
    private async Task ValidateCoreAsync()
    {
        if (DataContext is not WorkspaceTabViewModel { IsRunning: false } tab) return;
        _validationCancellation?.Cancel();
        using var operation = tab.Operations.Begin(T("validatingSyntaxOperation"), ApplicationOperationPriority.Normal);
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(operation.Token);
        _validationCancellation = cancellation;
        var document = CodeEditor.Document;
        var original = document.Text;
        var mode = tab.Mode;
        var profile = tab.Profile; var database = tab.Database; var collection = tab.Collection;
        var start = CodeEditor.SelectionLength > 0 ? CodeEditor.SelectionStart : 0;
        var length = CodeEditor.SelectionLength > 0 ? CodeEditor.SelectionLength : original.Length;
        try
        {
            var result = await tab.ValidateCodeAsync(original.Substring(start, length), mode == "Agregação", cancellation.Token);
            cancellation.Token.ThrowIfCancellationRequested();
            if (DataContext != tab || CodeEditor.Document != document || document.Text != original || tab.IsRunning || tab.Mode != mode ||
                tab.Profile != profile || tab.Database != database || tab.Collection != collection)
            { operation.Complete(ApplicationOperationStatus.Warning, T("textContextChangedDiscarded")); return; }
            var message = (length == original.Length ? T("editorPrefix") : T("selectionPrefix")) + result.Message;
            if (result.IsValid) { tab.Messages = message; tab.Errors = ""; tab.ResultTabIndex = 1; }
            else
            {
                tab.Errors = message; tab.ResultTabIndex = 2;
                CodeEditor.SelectionStart = start + Math.Clamp(result.Offset, 0, length);
                CodeEditor.SelectionEnd = start + Math.Clamp(result.Offset + result.Length, 0, length);
                CodeEditor.CaretIndex = CodeEditor.SelectionStart;
                CodeEditor.Focus();
            }
            operation.Complete(result.IsValid ? ApplicationOperationStatus.Success : ApplicationOperationStatus.Warning,
                result.IsValid ? T("validSyntax") : T("errorsAvailable"));
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        { operation.Complete(ApplicationOperationStatus.Cancelled, T("validationCancelled")); }
        catch (Exception ex)
            { tab.Errors = F("validationIncomplete", DesktopOperationErrorMessages.Describe(ex)); tab.ResultTabIndex = 2; operation.Complete(ApplicationOperationStatus.Error); }
        finally { if (ReferenceEquals(_validationCancellation, cancellation)) _validationCancellation = null; }
    }
    public Task FormattingTask { get; private set; } = Task.CompletedTask;
    private async void FormatCode(object? sender, RoutedEventArgs e) { FormattingTask = FormatCoreAsync(); await FormattingTask; }
    private async Task FormatCoreAsync()
    {
        if (DataContext is not WorkspaceTabViewModel tab) return;
        _formatCancellation?.Cancel();
        using var operation = tab.Operations.Begin(T("formattingQuery"), ApplicationOperationPriority.High);
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(operation.Token);
        _formatCancellation = cancellation;
        var document = CodeEditor.Document;
        var original = document.Text;
        var start = CodeEditor.SelectionLength > 0 ? CodeEditor.SelectionStart : 0;
        var length = CodeEditor.SelectionLength > 0 ? CodeEditor.SelectionLength : original.Length;
        try
        {
            var formatted = await tab.FormatCodeAsync(original.Substring(start, length), cancellation.Token);
            cancellation.Token.ThrowIfCancellationRequested();
            if (DataContext != tab || CodeEditor.Document != document || document.Text != original)
            { operation.Complete(ApplicationOperationStatus.Warning, T("formatChangedDiscarded")); return; }
            using (document.RunUpdate()) document.Replace(start, length, formatted);
            operation.Complete(ApplicationOperationStatus.Success, T("formatCompleted"));
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        { operation.Complete(ApplicationOperationStatus.Cancelled, T("formatCancelled")); }
        catch (Exception ex)
        { tab.Errors = F("formatFailed", ex.Message); tab.ResultTabIndex = 2; operation.Complete(ApplicationOperationStatus.Error, T("formatIncomplete")); }
        finally { if (ReferenceEquals(_formatCancellation, cancellation)) _formatCancellation = null; }
    }

    private async void ExportResults(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not WorkspaceTabViewModel tab || TopLevel.GetTopLevel(this) is not Window owner) return;
        var documents = tab.Documents.ToArray();
        try
        {
            var selection = await owner.StorageProvider.SaveFilePickerWithResultAsync(new FilePickerSaveOptions {
                Title = T("exportLoadedPage"), SuggestedFileName = "resultados.json", DefaultExtension = "json",
                FileTypeChoices = [new FilePickerFileType("Extended JSON") { Patterns = ["*.json"] }, new FilePickerFileType("CSV · proteção de fórmulas") { Patterns = ["*.csv"] }] });
            if (selection.File is not { } file) return;
            // O nome digitado pelo usuário deve prevalecer sobre o filtro inicial
            // do diálogo quando a extensão indicar explicitamente CSV.
            var csv = string.Equals(Path.GetExtension(file.Path.LocalPath), ".csv", StringComparison.OrdinalIgnoreCase)
                || (selection.SelectedFileType is { } selectedType && selectedType.Patterns?.Contains("*.csv") == true);
            using var operation = tab.Operations.Begin(F("exportingPage", documents.Length), ApplicationOperationPriority.High);
            try
            {
                await tab.ExportResultPageAsync(file.Path.LocalPath, documents, csv,
                    (done, total) => operation.Report(done, total, F("exportingPageProgress", done, total)), operation.Token);
                tab.Messages = F("pageExported", documents.Length) + (csv ? T("csvExportNote") : string.Empty);
                operation.Complete(ApplicationOperationStatus.Success, tab.Messages);
            }
            catch (OperationCanceledException) when (operation.Token.IsCancellationRequested)
            { tab.Messages = T("exportCancelled"); operation.Complete(ApplicationOperationStatus.Cancelled, tab.Messages); }
            catch
            { operation.Complete(ApplicationOperationStatus.Error, T("exportIncomplete")); throw; }
        }
        catch (Exception ex) { await Dialogs.ChooseAsync(owner, T("exportFailed"), DesktopOperationErrorMessages.Describe(ex, export: true), T("close")); }
    }

    private async void ChooseTarget(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not WorkspaceTabViewModel { IsRunning: false } tab || TopLevel.GetTopLevel(this) is not MainWindow { WorkspaceModel: { } vm } owner) return;
        var window = new Window { Title = T("targetWindowTitle"), Width = 480, SizeToContent = SizeToContent.Height, WindowStartupLocation = WindowStartupLocation.CenterOwner };
        var stack = new StackPanel { Spacing = 8, Margin = new Thickness(20) };
        stack.Children.Add(new TextBlock { Text = T("openConnectionLabel") });
        var connections = new ComboBox { ItemsSource = vm.Roots.Where(r => r.IsConnected).ToArray(), SelectedItem = vm.Roots.FirstOrDefault(r => r.Profile.Id == tab.Profile?.Id),
            ItemTemplate = new Avalonia.Controls.Templates.FuncDataTemplate<ExplorerNodeViewModel>((node, _) => new TextBlock { Text = node?.Profile.Name }) };
        stack.Children.Add(connections);
        stack.Children.Add(new TextBlock { Text = T("databaseLabel") });
        var database = new ComboBox(); stack.Children.Add(database);
        stack.Children.Add(new TextBlock { Text = T("legacyAggregationCollection"), IsVisible = !tab.IsConsole });
        var collection = new TextBox { Text = tab.Collection, IsVisible = !tab.IsConsole }; stack.Children.Add(collection);
        var info = new TextBlock { Text = T("openConnectionTarget") + " " + T("notExecuted"), TextWrapping = Avalonia.Media.TextWrapping.Wrap, Classes = { "muted" } }; stack.Children.Add(info);
        void UpdateBanks()
        {
            var root = connections.SelectedItem as ExplorerNodeViewModel;
            database.ItemsSource = root?.Children.Select(c => c.Database).ToArray() ?? [];
            database.SelectedItem = root?.Children.FirstOrDefault(c => c.Database == tab.Database)?.Database ?? root?.Children.FirstOrDefault()?.Database;
        }
        connections.SelectionChanged += (_, _) => UpdateBanks(); UpdateBanks();
        var apply = new Button { Content = T("applyTarget"), HorizontalAlignment = HorizontalAlignment.Right, Classes = { "primary" } };
        apply.Click += (_, _) =>
        {
            var profile = (connections.SelectedItem as ExplorerNodeViewModel)?.Profile;
            if (profile is null || database.SelectedItem is not string bank) { info.Text = T("chooseOpenConnectionDatabase"); return; }
            vm.BindActiveTab(profile, bank, collection.Text?.Trim() ?? "");
            window.Close();
        };
        stack.Children.Add(apply); window.Content = stack;
        window.KeyDown += (_, args) => { if (args.Key == Avalonia.Input.Key.Escape) { args.Handled = true; window.Close(); } };
        await window.ShowDialog(owner);
    }

    private async void OpenHistory(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not WorkspaceTabViewModel tab || TopLevel.GetTopLevel(this) is not Window owner) return;
        await tab.LoadHistoryCommand.ExecuteAsync(null);
        var window = new HistoryWindow { DataContext = tab };
        await window.ShowDialog(owner);
    }
}
