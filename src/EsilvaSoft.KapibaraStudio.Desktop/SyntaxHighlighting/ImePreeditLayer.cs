using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.TextFormatting;

namespace EsilvaSoft.KapibaraStudio.Desktop.SyntaxHighlighting;

/// <summary>Draws uncommitted IME text over the text view without editing the document.</summary>
internal sealed class ImePreeditLayer : Control
{
    private readonly MongoTextEditor _editor;
    private string? _text;
    private int? _cursor;

    public ImePreeditLayer(MongoTextEditor editor)
    {
        _editor = editor;
        IsHitTestVisible = false;
        ClipToBounds = true;
        editor.TextArea.Caret.PositionChanged += InvalidateComposition;
        editor.TextArea.TextView.VisualLinesChanged += InvalidateComposition;
        editor.TextArea.TextView.ScrollOffsetChanged += InvalidateComposition;
    }

    public bool CanEdit => !_editor.IsReadOnly;

    public bool SetText(string? text, int? cursor)
    {
        bool changed = _text != text || _cursor != cursor;
        _text = text;
        _cursor = cursor;
        if (changed)
            InvalidateVisual();
        return changed;
    }

    private void InvalidateComposition(object? sender, EventArgs e)
    {
        if (!string.IsNullOrEmpty(_text))
            InvalidateVisual();
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        var area = _editor.TextArea;
        if (!CanEdit || !area.IsKeyboardFocusWithin || string.IsNullOrEmpty(_text) || _editor.Foreground is not { } foreground
            || area.TextView.GetVisualLine(area.Caret.Line) is null)
            return;

        var caret = area.Caret.CalculateCaretRectangle().Translate(-area.TextView.ScrollOffset);
        var typeface = new Typeface(_editor.FontFamily, _editor.FontStyle, _editor.FontWeight, _editor.FontStretch);
        using var layout = new TextLayout(_text, typeface, _editor.FontSize, foreground,
            textDecorations: TextDecorations.Underline, flowDirection: _editor.FlowDirection, lineHeight: caret.Height);
        var width = layout.WidthIncludingTrailingWhitespace + 1;
        if (_editor.Background is { } background)
            context.FillRectangle(background, new Rect(caret.Position, new Size(width, layout.Height)));
        layout.Draw(context, caret.Position);
        var cursor = layout.HitTestTextPosition(Math.Clamp(_cursor ?? _text.Length, 0, _text.Length)).X;
        context.FillRectangle(foreground, new Rect(caret.X + cursor, caret.Y, 1, caret.Height));
    }
}
