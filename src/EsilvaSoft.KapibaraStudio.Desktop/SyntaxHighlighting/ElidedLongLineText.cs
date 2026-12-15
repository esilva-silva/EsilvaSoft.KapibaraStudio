using System.Globalization;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.TextFormatting;
using AvaloniaEdit.Rendering;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.SyntaxHighlighting;

namespace EsilvaSoft.KapibaraStudio.Desktop.SyntaxHighlighting;

internal sealed class ElidedLongLineText(MongoTextEditor editor, int length, int target)
    : FormattedTextElement(" ⟪" + length.ToString("N0", CultureInfo.GetCultureInfo("pt-BR")) + " caracteres · continuar⟫ ", length)
{
    public override TextRun CreateTextRun(int startVisualColumn, ITextRunConstructionContext context)
    {
        var properties = context.GlobalTextRunProperties;
        var label = new FormattedText(" ⟪" + DocumentLength.ToString("N0", CultureInfo.GetCultureInfo("pt-BR")) + " caracteres · continuar⟫ ",
            CultureInfo.GetCultureInfo("pt-BR"), FlowDirection.LeftToRight, properties.Typeface,
            properties.FontRenderingEmSize, SyntaxStyles.Brush(editor, SyntaxTokenType.Warning));
        return new FormattedTextRun(new FormattedTextElement(label, DocumentLength), properties);
    }
    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        if (!e.GetCurrentPoint(editor).Properties.IsLeftButtonPressed) return;
        e.Handled = true; editor.CaretIndex = target; editor.SelectionStart = editor.SelectionEnd = target; editor.Focus();
    }
}
