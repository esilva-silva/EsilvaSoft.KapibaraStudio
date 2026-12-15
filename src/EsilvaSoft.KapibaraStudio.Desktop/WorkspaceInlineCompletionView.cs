using EsilvaSoft.KapibaraStudio.Desktop.SyntaxHighlighting;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.VisualTree;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Completion;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.SyntaxHighlighting;

namespace EsilvaSoft.KapibaraStudio.Desktop;

internal sealed class WorkspaceInlineCompletionView(
    WorkspaceTabView view,
    Action invalidateCompletion,
    Action<bool> setAccepting,
    Action<CompletionContext?, string> rememberAcceptance)
{
    private InlineCompletionSuggestion? _inlineSuggestion;
    private AutocompleteResult? _completion;
    private string? _completionOriginal;
    private int _completionCaret;

    internal void Clear()
    {
        _completion = null; _completionOriginal = null; _inlineSuggestion = null;
        view.CompletionPanel.IsVisible = false;
    }

    internal void Show(InlineCompletionSuggestion result, string original, int caret)
    {
        _completion = new AutocompleteResult(result.Text, result.IsAi, result.Description);
        _inlineSuggestion = result;
        _completionOriginal = original; _completionCaret = caret;
        view.CompletionPanel.IsVisible = true;
        PositionGhostText();
    }

    internal bool AcceptCompletion()
    {
        if (_completion is not { } completion || _completionOriginal is not { } original || view.DataContext is not WorkspaceTabViewModel tab
            || view.CodeEditor.Text != original || view.CodeEditor.CaretIndex != _completionCaret || !tab.Autocomplete.Settings.Enabled) return false;
        var caret = _completionCaret;
        var count = tab.Autocomplete.Settings.IncrementalTab ? IncrementalCompletion.NextLength(completion.Text) : completion.Text.Length;
        // Capturado antes de invalidar, que descarta a sugestão: o sinal de uso precisa da mesma chave do ranqueamento.
        var suggestion = _inlineSuggestion;
        invalidateCompletion();
        setAccepting(true);
        try
        {
            view.CodeEditor.SelectionStart = view.CodeEditor.SelectionEnd = caret;
            view.CodeEditor.SelectedText = completion.Text[..count];
            view.CodeEditor.CaretIndex = caret + count;
            view.CodeEditor.SelectionStart = view.CodeEditor.SelectionEnd = view.CodeEditor.CaretIndex;
        }
        finally { setAccepting(false); }
        if (count < completion.Text.Length)
        {
            _completion = completion with { Text = completion.Text[count..] };
            _inlineSuggestion = suggestion is null ? null : suggestion with { Text = suggestion.Text[count..] };
            _completionOriginal = view.CodeEditor.Text; _completionCaret = caret + count;
            view.CompletionPanel.IsVisible = true;
            PositionGhostText();
            return true;
        }
        // Sugestão inteiramente aceita: registra o uso do símbolo determinístico (nunca valores, nunca texto de IA) e
        // deixa o desfazer imediato virar sinal negativo, exatamente como no aceite pela lista.
        if (suggestion is { Context: not null, SymbolId.Length: > 0 } accepted)
        {
            tab.RecordCompletionAccepted(accepted.Context, accepted.SymbolId);
            rememberAcceptance(accepted.Context, accepted.SymbolId);
        }
        return true;
    }

    internal void PositionGhostText()
    {
        if (!view.CompletionPanel.IsVisible || _completion is null || _completionOriginal is not { } original) return;
        var textView = view.CodeEditor.TextArea.TextView;
        view.CompletionPanel.Background = view.CodeEditor.Background;
        if (textView.TranslatePoint(default, view.GhostLayer) is { } viewportOrigin)
            view.GhostLayer.Clip = new RectangleGeometry(new Rect(viewportOrigin, textView.Bounds.Size));
        var caret = _completionCaret;
        var lineRange = view.CodeEditor.VisibleLineRange(caret);
        var lineStart = lineRange.Start;
        var suffixEnd = view.CodeEditor.Document.GetLineByOffset(caret).Length > SyntaxHighlightingOptions.LongLineThreshold
            ? lineRange.End : Math.Min(original.Length, caret + 32768);
        if (textView.TranslatePoint(view.CodeEditor.PositionInTextView(lineStart), view.GhostLayer) is not { } point) return;
        Canvas.SetLeft(view.CompletionPanel, point.X); Canvas.SetTop(view.CompletionPanel, point.Y);
        view.CompletionPanel.Width = Math.Max(0, view.GhostLayer.Bounds.Width - point.X - 16);
        view.CompletionPanel.Height = Math.Max(0, view.GhostLayer.Bounds.Height - point.Y - 16);
        if (textView.TranslatePoint(view.CodeEditor.PositionInTextView(caret), view.GhostLayer) is { } caretPoint)
        {
            Canvas.SetLeft(view.GhostCaret, caretPoint.X); Canvas.SetTop(view.GhostCaret, caretPoint.Y);
        }
        view.CompletionText.Show(original[lineStart..caret], _completion.Text, original[caret..suffixEnd],
            SyntaxHighlighting.SyntaxStyles.Brush(view.CodeEditor, SyntaxTokenType.Default),
            SyntaxHighlighting.SyntaxStyles.Brush(view.CompletionText, SyntaxTokenType.GhostText),
            view.CodeEditor.Snapshot is { } snapshot && snapshot.Text == original ? snapshot : null, lineStart);
    }
}
