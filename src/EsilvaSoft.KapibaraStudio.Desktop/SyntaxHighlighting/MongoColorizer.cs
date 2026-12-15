using Avalonia.Media;
using AvaloniaEdit.Document;
using AvaloniaEdit.Rendering;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.SyntaxHighlighting;

namespace EsilvaSoft.KapibaraStudio.Desktop.SyntaxHighlighting;

internal sealed class MongoColorizer(MongoTextEditor editor) : DocumentColorizingTransformer
{
    protected override void ColorizeLine(DocumentLine line)
    {
        if (editor.Snapshot is not { } snapshot || !ReferenceEquals(snapshot.Text, editor.Text)) return;
        var visible = LongLineElementGenerator.VisibleRange(line, editor.CaretIndex);
        var low = 0; var high = snapshot.Tokens.Count;
        while (low < high)
        {
            var middle = low + (high - low) / 2; var token = snapshot.Tokens[middle];
            if (token.Start + token.Length <= visible.Start) low = middle + 1; else high = middle;
        }
        var caret = editor.CaretIndex;
        var bracket = snapshot.Brackets.ContainsKey(caret) ? caret : snapshot.Brackets.ContainsKey(caret - 1) ? caret - 1 : -1;
        var partner = bracket < 0 ? -1 : snapshot.Brackets[bracket];
        for (var i = low; i < snapshot.Tokens.Count; i++)
        {
            var token = snapshot.Tokens[i];
            if (token.Start >= visible.End) break;
            var start = Math.Max(token.Start, visible.Start); var end = Math.Min(token.Start + token.Length, visible.End);
            if (start >= end) continue;
            var type = token.Start == bracket || token.Start == partner ? partner < 0 ? SyntaxTokenType.UnmatchedBracket : SyntaxTokenType.MatchingBracket : token.Type;
            ChangeLinePart(start, end, element =>
            {
                element.TextRunProperties.SetForegroundBrush(SyntaxStyles.Brush(editor, type));
                if (type is SyntaxTokenType.MatchingBracket or SyntaxTokenType.UnmatchedBracket)
                    element.TextRunProperties.SetTextDecorations(new TextDecorationCollection { new TextDecoration { Location = TextDecorationLocation.Underline } });
            });
        }
    }
}
