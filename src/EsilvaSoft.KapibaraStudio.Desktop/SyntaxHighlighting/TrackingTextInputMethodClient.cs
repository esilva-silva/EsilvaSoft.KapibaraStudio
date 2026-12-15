using Avalonia;
using Avalonia.Input;
using Avalonia.Input.TextInput;

namespace EsilvaSoft.KapibaraStudio.Desktop.SyntaxHighlighting;

internal sealed class TrackingTextInputMethodClient : TextInputMethodClient
{
    private readonly Action<bool> _compositionChanged;
    private readonly ImePreeditLayer? _preeditLayer;

    public TrackingTextInputMethodClient(TextInputMethodClient inner, ImePreeditLayer? preeditLayer, Action<bool> compositionChanged)
    {
        Inner = inner;
        _preeditLayer = inner.SupportsPreedit ? null : preeditLayer;
        _compositionChanged = compositionChanged;
        Inner.TextViewVisualChanged += OnTextViewVisualChanged;
        Inner.CursorRectangleChanged += OnCursorRectangleChanged;
        Inner.SurroundingTextChanged += OnSurroundingTextChanged;
        Inner.SelectionChanged += OnSelectionChanged;
        Inner.ResetRequested += OnResetRequested;
        Inner.InputPaneActivationRequested += OnInputPaneActivationRequested;
    }

    public void Detach()
    {
        _preeditLayer?.SetText(null, null);
        Inner.TextViewVisualChanged -= OnTextViewVisualChanged;
        Inner.CursorRectangleChanged -= OnCursorRectangleChanged;
        Inner.SurroundingTextChanged -= OnSurroundingTextChanged;
        Inner.SelectionChanged -= OnSelectionChanged;
        Inner.ResetRequested -= OnResetRequested;
        Inner.InputPaneActivationRequested -= OnInputPaneActivationRequested;
    }

    private void OnTextViewVisualChanged(object? sender, EventArgs e) => RaiseTextViewVisualChanged();
    private void OnCursorRectangleChanged(object? sender, EventArgs e) => RaiseCursorRectangleChanged();
    private void OnSurroundingTextChanged(object? sender, EventArgs e) => RaiseSurroundingTextChanged();
    private void OnSelectionChanged(object? sender, EventArgs e) => RaiseSelectionChanged();
    private void OnResetRequested(object? sender, EventArgs e)
    {
        if (_preeditLayer?.SetText(null, null) == true)
            _compositionChanged(false);
        RequestReset();
    }
    private void OnInputPaneActivationRequested(object? sender, EventArgs e) => RaiseInputPaneActivationRequested();

    public TextInputMethodClient Inner { get; }
    public override Visual TextViewVisual => Inner.TextViewVisual;
    public override bool SupportsPreedit => Inner.SupportsPreedit || _preeditLayer is { CanEdit: true };
    public override bool SupportsSurroundingText => Inner.SupportsSurroundingText;
    public override string SurroundingText => Inner.SurroundingText;
    public override Rect CursorRectangle => Inner.CursorRectangle;
    public override TextSelection Selection { get => Inner.Selection; set => Inner.Selection = value; }
    public override void SetPreeditText(string? text)
    {
        Inner.SetPreeditText(text!);
        _preeditLayer?.SetText(text, null);
        _compositionChanged(!string.IsNullOrEmpty(text));
    }
    public override void SetPreeditText(string? text, int? cursor)
    {
        Inner.SetPreeditText(text!, cursor);
        _preeditLayer?.SetText(text, cursor);
        _compositionChanged(!string.IsNullOrEmpty(text));
    }
    public override void ExecuteContextMenuAction(ContextMenuAction action) => Inner.ExecuteContextMenuAction(action);
}
