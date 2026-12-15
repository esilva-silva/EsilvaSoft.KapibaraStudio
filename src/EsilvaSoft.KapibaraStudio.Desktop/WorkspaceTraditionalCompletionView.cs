using EsilvaSoft.KapibaraStudio.Desktop.SyntaxHighlighting;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;
using Avalonia.VisualTree;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Completion;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Context;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Text;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

namespace EsilvaSoft.KapibaraStudio.Desktop;

/// <summary>Traditional (Ctrl+Space) completion list: presenter state, documentation preview and item acceptance.</summary>
internal sealed class WorkspaceTraditionalCompletionView(
    WorkspaceTabView view,
    WorkspaceAiCompletionView aiCompletion,
    Func<long> sessionVersion,
    Action invalidateCompletion,
    Action<bool> setAccepting,
    Action<TextSpan, int> reanchorSnippet,
    Action<int, IReadOnlyList<SnippetPlaceholder>> beginSnippet,
    Action<CompletionContext?, string> rememberAcceptance)
{
    private static string T(string key) => LocalizationViewModel.Current.Resolve(key);
    private static string F(string key, params object?[] args) => LocalizationViewModel.Current.Format(key, args);
    private readonly CompletionWindowPresenter _traditionalPresenter = new();
    private CancellationTokenSource? _traditionalDocumentationCancellation;
    private long _traditionalDocumentationGeneration;
    private string? _traditionalCompletionDocument;
    private bool _traditionalCompletionIncomplete;
    /// <summary>Contexto que produziu a lista exibida; usado para registrar o uso com a mesma chave do ranqueamento.</summary>
    private CompletionContext? _traditionalCompletionContext;

    internal bool IsOpen => _traditionalPresenter.IsOpen;

    internal void CancelPendingTrigger() => _traditionalTriggerGeneration++;

    internal void Refilter()
    {
        _traditionalPresenter.SetFilter(CurrentCompletionPrefix());
        RefreshTraditionalCompletionList();
    }

    internal void Move(int delta)
    {
        _traditionalPresenter.Move(delta);
        RefreshTraditionalCompletionList();
    }

    /// <summary>Status shown while a request is in flight; distinct from every other status text below.</summary>
    private static string TraditionalCompletionLoadingText => T("traditionalLoading");
    /// <summary>Status shown when the provider fails; distinct from "no suggestions" (which means it succeeded with zero matches).</summary>
    private static string TraditionalCompletionErrorText => T("traditionalSuggestionsError");
    /// <summary>Status shown when there is no completion provider for this tab at all (feature unavailable, not "no matches").</summary>
    private static string TraditionalCompletionUnavailableText => T("traditionalUnavailable");

    private void ShowTraditionalCompletion(IEnumerable<CompletionItem> items, bool isIncomplete = false, CompletionContext? context = null)
    {
        _traditionalPresenter.Show(items);
        _traditionalCompletionDocument = view.CodeEditor.Text ?? "";
        _traditionalCompletionIncomplete = isIncomplete;
        _traditionalCompletionContext = context;
        view.TraditionalCompletionPanel.IsVisible = true;
        RefreshTraditionalCompletionList();
        PositionTraditionalCompletionPanel();
    }

    /// <summary>Visible feedback while the request is running; the presenter itself stays closed so a text change
    /// during this window still flows through the normal invalidate/reopen path instead of being swallowed as a refilter.</summary>
    private void ShowTraditionalCompletionLoading()
    {
        view.TraditionalCompletionPanel.IsVisible = true;
        view.TraditionalCompletionList.ItemsSource = Array.Empty<CompletionItem>();
        view.TraditionalCompletionList.SelectedItem = null;
        view.TraditionalCompletionStatus.Text = TraditionalCompletionLoadingText;
        if (view.FindControl<TextBlock>("TraditionalCompletionDocumentation") is { } documentation) documentation.Text = "";
        PositionTraditionalCompletionPanel();
    }

    /// <summary>
    /// Motivo que abriu esta lista como fallback da IA explícita (<c>Ctrl+;</c>), quando foi o caso. Vive no mesmo
    /// ciclo da lista: é definido logo depois da invalidação que precede a consulta e apagado por
    /// <see cref="CloseTraditionalCompletion"/>. Fica em um campo, e não escrito uma vez na linha de estado, porque
    /// refiltrar a lista reescreve aquela linha — e o motivo precisa sobreviver ao refiltro.
    /// </summary>
    private string? _traditionalCompletionReason;

    internal void ShowTraditionalCompletionMessage(string text)
    {
        _traditionalPresenter.Show([]);
        view.TraditionalCompletionPanel.IsVisible = true;
        view.TraditionalCompletionList.ItemsSource = Array.Empty<CompletionItem>();
        view.TraditionalCompletionList.SelectedItem = null;
        view.TraditionalCompletionStatus.Text = text;
        if (view.FindControl<TextBlock>("TraditionalCompletionDocumentation") is { } documentation) documentation.Text = "";
        PositionTraditionalCompletionPanel();
    }

    private void PositionTraditionalCompletionPanel()
    {
        var availableWidth = Math.Max(0, view.TraditionalCompletionLayer.Bounds.Width);
        var panelWidth = Math.Min(400, availableWidth);
        view.TraditionalCompletionPanel.Width = panelWidth > 0 ? panelWidth : 400;
        var caret = Math.Clamp(view.CodeEditor.CaretIndex, 0, view.CodeEditor.Document.TextLength);
        if (view.CodeEditor.TextArea.TextView.TranslatePoint(view.CodeEditor.PositionInTextView(caret), view.TraditionalCompletionLayer) is { } point)
        {
            var effectiveWidth = view.TraditionalCompletionPanel.Width > 0 ? view.TraditionalCompletionPanel.Width : 400;
            var maxLeft = Math.Max(0, view.TraditionalCompletionLayer.Bounds.Width - effectiveWidth);
            Canvas.SetLeft(view.TraditionalCompletionPanel, Math.Clamp(point.X, 0, maxLeft));
            const double panelHeight = 180;
            var below = point.Y + view.CodeEditor.LineHeight;
            var top = below + panelHeight <= view.TraditionalCompletionLayer.Bounds.Height
                ? below
                : Math.Max(0, point.Y - panelHeight);
            Canvas.SetTop(view.TraditionalCompletionPanel, top);
        }
    }

    private void RefreshTraditionalCompletionList()
    {
        // Captured before ItemsSource changes: assigning a new array that still contains the same selected item
        // instance makes the ListBox keep that old selection and raise SelectionChanged for it before we get to set
        // SelectedItem below. TraditionalCompletionSelectionChanged would otherwise feed that stale reselection back
        // into the presenter (undoing Move/Select), so the explicit SelectedItem assignment must use this captured
        // value instead of re-reading _traditionalPresenter.Selected after ItemsSource has already round-tripped it.
        var desired = _traditionalPresenter.Selected;
        view.TraditionalCompletionList.ItemsSource = _traditionalPresenter.Items.ToArray();
        view.TraditionalCompletionList.SelectedItem = desired;
        var summary = _traditionalPresenter.Items.Count == 0
            ? T("noSuggestionsMatch")
            : F("traditionalItemsStatus", _traditionalPresenter.Items.Count, _traditionalCompletionIncomplete ? T("traditionalDataLoading") : "", TraditionalCompletionShortcutsText());
        view.TraditionalCompletionStatus.Text = _traditionalCompletionReason is { Length: > 0 } reason ? $"{reason} · {summary}" : summary;
        ResolveTraditionalDocumentation(desired);
    }

    /// <summary>
    /// Formats the effective gestures for the list's own commands instead of a fixed "↑↓ mover · Enter/Tab aceita ·
    /// Esc fecha": a session that rebinds any of them would otherwise leave the status line describing a shortcut
    /// that no longer works.
    /// </summary>
    private string TraditionalCompletionShortcutsText()
    {
        if (view.DataContext is not WorkspaceTabViewModel tab) return "";
        var move = WorkspaceTabView.JoinGestures(tab.GestureText(EditorCommandIds.CompletionPrevious), tab.GestureText(EditorCommandIds.CompletionNext));
        var accept = WorkspaceTabView.JoinGestures(tab.GestureText(EditorCommandIds.CompletionAcceptEnter), tab.GestureText(EditorCommandIds.CompletionAccept));
        var close = WorkspaceTabView.JoinGestures(tab.GestureText(EditorCommandIds.CompletionClose));
        return $"{move} {T("moveVerb")} · {accept} {T("acceptVerb")} · {close} {T("closeVerb")}";
    }

    /// <summary>Immediately before the caret: the two characters this editor treats as automatic-open triggers.
    /// Reads the native, anchor-tracked CaretOffset instead of the cached CaretIndex wrapper, which a genuine
    /// keystroke can still be catching up to when the Text change notification for that same keystroke runs.</summary>
    private bool IsTraditionalTriggerCharacterAtCaret()
    {
        var text = view.CodeEditor.Text ?? "";
        var caret = Math.Clamp(view.CodeEditor.CaretOffset, 0, text.Length);
        return caret > 0 && text[caret - 1] is '.' or '$';
    }

    /// <summary>Re-evaluated one dispatcher tick later, once this keystroke's own property cascade has settled;
    /// see the call site in <c>EditorCompletionChanged</c> for why it cannot run inline.</summary>
    private long _traditionalTriggerGeneration;

    internal void ScheduleTraditionalTriggerCheck(WorkspaceTabViewModel tab)
    {
        var generation = ++_traditionalTriggerGeneration;
        var document = view.CodeEditor.Text;
        Dispatcher.UIThread.Post(() =>
        {
            if (generation == _traditionalTriggerGeneration && view.CodeEditor.Text == document && !aiCompletion.IsActive
                && view.DataContext == tab && !_traditionalPresenter.IsOpen && view.CodeEditor.SelectionStart == view.CodeEditor.SelectionEnd
                && view.CodeEditor.IsKeyboardFocusWithin && IsTraditionalTriggerCharacterAtCaret())
                Show(CompletionTrigger.TriggerCharacter);
        });
    }

    internal void CloseTraditionalCompletion()
    {
        _traditionalPresenter.Close();
        _traditionalDocumentationCancellation?.Cancel();
        _traditionalDocumentationCancellation = null;
        _traditionalDocumentationGeneration++;
        _traditionalCompletionDocument = null;
        _traditionalCompletionIncomplete = false;
        _traditionalCompletionContext = null;
        _traditionalCompletionReason = null;
        if (view.FindControl<TextBlock>("TraditionalCompletionDocumentation") is { } documentation) documentation.Text = "";
        if (view.FindControl<Border>("TraditionalCompletionPanel") is { } panel) panel.IsVisible = false;
    }

    /// <summary>
    /// Reads the native, anchor-tracked <c>CaretOffset</c> instead of the wrapped <c>CaretIndex</c> property, exactly
    /// like <see cref="IsTraditionalTriggerCharacterAtCaret"/>: while a Text change notification for a genuine
    /// keystroke is still running, <c>CaretIndex</c> can still hold the pre-keystroke value (it only catches up once
    /// its own, separately-raised property change fires). Using the stale wrapper here would filter the list one
    /// character behind whatever the user just typed.
    /// </summary>
    private string CurrentCompletionPrefix()
    {
        var text = view.CodeEditor.Text ?? "";
        var caret = Math.Clamp(view.CodeEditor.CaretOffset, 0, text.Length);
        var start = caret;
        while (start > 0 && (char.IsLetterOrDigit(text[start - 1]) || text[start - 1] is '_' or '$')) start--;
        return text[start..caret];
    }

    internal bool AcceptTraditionalCompletion()
    {
        var item = _traditionalPresenter.Selected;
        if (item is null) return false;
        var text = item.Edit.NewText;
        IReadOnlyList<SnippetPlaceholder>? placeholders = null;
        if (item.Edit.IsSnippet && SnippetTemplate.TryParse(text, out var template, out _))
        {
            var expansion = template!.Expand(); text = expansion.Text; placeholders = expansion.Placeholders;
        }
        var original = view.CodeEditor.Text ?? "";
        var caret = Math.Clamp(view.CodeEditor.CaretIndex, 0, original.Length);
        var exactEdit = string.Equals(original, _traditionalCompletionDocument, StringComparison.Ordinal);
        var replacement = exactEdit ? item.Edit.ReplaceRange : new TextSpan(caret - CurrentCompletionPrefix().Length, CurrentCompletionPrefix().Length);
        if (replacement.Start < 0 || replacement.End > original.Length) { CloseTraditionalCompletion(); return false; }
        var start = replacement.Start;
        setAccepting(true);
        try
        {
            using (view.CodeEditor.Document.RunUpdate()) view.CodeEditor.Document.Replace(start, replacement.Length, text);
            view.CodeEditor.CaretIndex = start + text.Length;
            view.CodeEditor.SelectionStart = view.CodeEditor.SelectionEnd = view.CodeEditor.CaretIndex;
        }
        finally { setAccepting(false); }
        // Accepting an ordinary list item inside a snippet must reanchor the active placeholder.
        if (placeholders is null) reanchorSnippet(replacement, text.Length);
        // Capturado antes de fechar a lista, que descarta o contexto: aceite e ranqueamento usam a mesma chave.
        if (view.DataContext is WorkspaceTabViewModel accepted)
        {
            accepted.RecordCompletionAccepted(_traditionalCompletionContext, item.SymbolId);
            rememberAcceptance(_traditionalCompletionContext, item.SymbolId);
        }
        CloseTraditionalCompletion();
        if (placeholders is not null) beginSnippet(start, placeholders);
        return true;
    }

    internal void SelectionChanged()
    {
        if (view.TraditionalCompletionList.SelectedItem is CompletionItem item)
        {
            _traditionalPresenter.Select(item.SymbolId);
            ResolveTraditionalDocumentation(item);
        }
    }

    private async void ResolveTraditionalDocumentation(CompletionItem? item)
    {
        _traditionalDocumentationCancellation?.Cancel();
        if (item is null || !view.TraditionalCompletionPanel.IsVisible) return;
        var generation = ++_traditionalDocumentationGeneration;
        var document = _traditionalCompletionDocument;
        var cancellation = new CancellationTokenSource();
        _traditionalDocumentationCancellation = cancellation;
        view.TraditionalCompletionDocumentation.Text = T("loadingDetails");
        try
        {
            var resolved = await Task.Run(() => CompletionDocumentationResolver.Resolve(item, cancellation.Token), cancellation.Token);
            if (generation != _traditionalDocumentationGeneration || cancellation.IsCancellationRequested || !view.TraditionalCompletionPanel.IsVisible
                || !string.Equals(document, view.CodeEditor.Text ?? "", StringComparison.Ordinal) || _traditionalPresenter.Selected?.SymbolId != item.SymbolId) return;
            view.TraditionalCompletionDocumentation.Text = resolved.Text;
        }
        catch (OperationCanceledException) { }
        finally
        {
            if (ReferenceEquals(_traditionalDocumentationCancellation, cancellation)) _traditionalDocumentationCancellation = null;
            cancellation.Dispose();
        }
    }

    /// <param name="trigger">Como a lista foi pedida.</param>
    /// <param name="reason">
    /// Linha de estado a acompanhar a lista. Só a IA explícita a fornece, quando abre a lista como fallback: é ela
    /// que transforma "a lista abriu do nada" em "a lista abriu porque a IA não pôde atender, e por este motivo".
    /// </param>
    internal async void Show(CompletionTrigger trigger = CompletionTrigger.Invoked, string? reason = null)
    {
        if (view.DataContext is not WorkspaceTabViewModel tab) return;
        if (view.CodeEditor.SelectionStart != view.CodeEditor.SelectionEnd) return;
        var selectedSymbol = _traditionalPresenter.Selected?.SymbolId;
        var started = System.Diagnostics.Stopwatch.GetTimestamp();
        invalidateCompletion();
        // Depois da invalidação, que fecha a lista anterior e apagaria o motivo junto com ela.
        _traditionalCompletionReason = reason;
        if (tab.TraditionalCompletion is null)
        {
            ShowTraditionalCompletionMessage(reason is { Length: > 0 } explained
                ? $"{explained} · {TraditionalCompletionUnavailableText}" : TraditionalCompletionUnavailableText);
            return;
        }
        AutocompleteMetrics.CompletionRequested.Add(1,
            new KeyValuePair<string, object?>("modality", "list"),
            new KeyValuePair<string, object?>("trigger", trigger == CompletionTrigger.Invoked ? "invoked" : "trigger-character"));
        var version = sessionVersion();
        var original = tab.Text;
        var caret = Math.Clamp(view.CodeEditor.CaretIndex, 0, original.Length);
        var mode = tab.Mode;
        var profile = tab.Profile; var database = tab.Database; var collection = tab.Collection;
        bool IsCurrent() => sessionVersion() == version && view.CodeEditor.CaretIndex == caret && tab.Text == original
            && view.DataContext == tab && tab.Profile == profile && tab.Database == database && tab.Collection == collection && tab.Mode == mode;
        ShowTraditionalCompletionLoading();
        try
        {
            AutocompleteMetrics.UiDispatcherTime.Record(System.Diagnostics.Stopwatch.GetElapsedTime(started).TotalMilliseconds,
                new KeyValuePair<string, object?>("handler", "list"));
            // Owned per tab (EditorRequestScope), not a raw view-level CancellationTokenSource: superseding or
            // discarding this call never depends on which view instance happens to be bound right now.
            var traditional = await tab.GetTraditionalCompletionsAsync(new Language.Text.AvaloniaTextSnapshot(view.CodeEditor.Document), caret, CancellationToken.None, trigger);
            if (!IsCurrent()) return;
            ShowTraditionalCompletion(traditional.Items, traditional.IsIncomplete, traditional.Context);
            if (selectedSymbol is not null && _traditionalPresenter.Select(selectedSymbol) is not null) RefreshTraditionalCompletionList();
        }
        catch (OperationCanceledException) { if (IsCurrent()) CloseTraditionalCompletion(); }
        catch (Exception)
        {
            tab.Messages = T("traditionalUnavailable");
            if (IsCurrent()) ShowTraditionalCompletionMessage(TraditionalCompletionErrorText);
        }
    }
}
