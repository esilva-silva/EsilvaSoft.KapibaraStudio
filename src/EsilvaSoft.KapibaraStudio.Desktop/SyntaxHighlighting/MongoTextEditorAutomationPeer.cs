using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;

namespace EsilvaSoft.KapibaraStudio.Desktop.SyntaxHighlighting;

internal sealed class MongoTextEditorAutomationPeer : ControlAutomationPeer, IValueProvider
{
    private readonly MongoTextEditor _editor;

    public MongoTextEditorAutomationPeer(MongoTextEditor editor) : base(editor)
    {
        _editor = editor;
        editor.PropertyChanged += EditorPropertyChanged;
    }

    public bool IsReadOnly => _editor.IsReadOnly;
    public string Value => _editor.Text;

    public void SetValue(string? value)
    {
        if (!_editor.IsEffectivelyEnabled || IsReadOnly)
            throw new InvalidOperationException("The editor cannot be modified.");

        _editor.SetCurrentValue(MongoTextEditor.TextProperty, value ?? string.Empty);
    }

    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Edit;
    protected override bool HasKeyboardFocusCore() => _editor.IsKeyboardFocusWithin;
    protected override void SetFocusCore() => _editor.TextArea.Focus();

    private void EditorPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs change)
    {
        if (change.Property == MongoTextEditor.TextProperty)
            RaisePropertyChangedEvent(ValuePatternIdentifiers.ValueProperty, change.OldValue, change.NewValue);
        else if (change.Property == MongoTextEditor.IsReadOnlyProperty)
            RaisePropertyChangedEvent(ValuePatternIdentifiers.IsReadOnlyProperty, change.OldValue, change.NewValue);
    }
}
