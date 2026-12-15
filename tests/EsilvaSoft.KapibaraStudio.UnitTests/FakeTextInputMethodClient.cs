using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Input.TextInput;
using Avalonia.Interactivity;
using Avalonia.Media;
using EsilvaSoft.KapibaraStudio.Desktop.SyntaxHighlighting;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class FakeTextInputMethodClient : TextInputMethodClient
{
    public int PreeditCalls { get; private set; }
    public override Visual TextViewVisual => new Visual();
    public override bool SupportsPreedit => true;
    public override bool SupportsSurroundingText => true;
    public override string SurroundingText => "";
    public override Rect CursorRectangle => default;
    public override TextSelection Selection { get; set; }
    public override void SetPreeditText(string? text) => PreeditCalls++;
    public override void SetPreeditText(string? text, int? cursor) => PreeditCalls++;
    public override void ExecuteContextMenuAction(ContextMenuAction action) { }

    public void NotifyPlatform()
    {
        RaiseTextViewVisualChanged();
        RaiseCursorRectangleChanged();
        RaiseSurroundingTextChanged();
        RaiseSelectionChanged();
        RequestReset();
        RaiseInputPaneActivationRequested();
    }
}
