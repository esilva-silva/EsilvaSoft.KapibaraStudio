using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;

namespace EsilvaSoft.KapibaraStudio.Desktop;

public sealed class PreferenceRow : ContentControl
{
    public static readonly StyledProperty<string> LabelProperty =
        AvaloniaProperty.Register<PreferenceRow, string>(nameof(Label), "");
    public static readonly StyledProperty<string?> HintProperty =
        AvaloniaProperty.Register<PreferenceRow, string?>(nameof(Hint));

    public string Label { get => GetValue(LabelProperty); set => SetValue(LabelProperty, value); }
    public string? Hint { get => GetValue(HintProperty); set => SetValue(HintProperty, value); }

    private Control? _editor;
    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        _editor = e.NameScope.Find<Control>("EditorHost");
        ArrangeEditor();
    }

    protected override void OnSizeChanged(SizeChangedEventArgs e)
    {
        base.OnSizeChanged(e);
        ArrangeEditor();
    }

    private void ArrangeEditor()
    {
        if (_editor is null) return;
        var narrow = Bounds.Width < 560 && Content is not ToggleSwitch;
        Grid.SetRow(_editor, narrow ? 1 : 0);
        Grid.SetColumn(_editor, narrow ? 0 : 1);
        _editor.HorizontalAlignment = narrow ? HorizontalAlignment.Left : HorizontalAlignment.Right;
        _editor.MaxWidth = narrow ? Math.Max(0, Bounds.Width) : Math.Min(380, Bounds.Width * .51);
        _editor.Margin = narrow ? new Thickness(0, 8, 0, 0) : new Thickness(16, 0, 0, 0);
    }
}
