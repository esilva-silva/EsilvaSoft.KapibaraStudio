using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Text;
using System.Text;

namespace EsilvaSoft.KapibaraStudio.Autocomplete.Core.Completion;

/// <summary>
/// A parsed, intentionally small LSP snippet. Parsing before insertion keeps malformed
/// catalog data from reaching the editor and keeps placeholder offsets deterministic.
/// </summary>
public sealed class SnippetTemplate
{
    private readonly IReadOnlyList<SnippetTemplatePart> _parts;

    private SnippetTemplate(string source, IReadOnlyList<SnippetTemplatePart> parts)
    {
        Source = source;
        _parts = parts;
    }

    public string Source { get; }

    public static SnippetTemplate Parse(string source)
    {
        ArgumentNullException.ThrowIfNull(source);
        var parser = new SnippetTemplateParser(source);
        return new SnippetTemplate(source, parser.Parse());
    }

    public static bool TryParse(string? source, out SnippetTemplate? template, out string? error)
    {
        template = null;
        error = null;
        if (source is null)
        {
            error = "O snippet não pode ser nulo.";
            return false;
        }

        try
        {
            template = Parse(source);
            return true;
        }
        catch (FormatException exception)
        {
            error = exception.Message;
            return false;
        }
    }

    public SnippetExpansion Expand()
    {
        var text = new StringBuilder();
        var placeholders = new List<SnippetPlaceholder>();
        Expand(_parts, text, placeholders);
        return new SnippetExpansion(text.ToString(), placeholders);
    }

    private static void Expand(IReadOnlyList<SnippetTemplatePart> parts, StringBuilder text, List<SnippetPlaceholder> placeholders)
    {
        foreach (var part in parts)
        {
            switch (part)
            {
                case SnippetTextPart literal:
                    text.Append(literal.Value);
                    break;
                case SnippetTabStopPart tabStop:
                    placeholders.Add(new(tabStop.Index, new TextSpan(text.Length, 0), null, []));
                    break;
                case SnippetPlaceholderPart placeholder:
                    var start = text.Length;
                    Expand(placeholder.Default, text, placeholders);
                    placeholders.Add(new(placeholder.Index, new TextSpan(start, text.Length - start), null, []));
                    break;
                case SnippetChoicePart choice:
                    var choiceStart = text.Length;
                    text.Append(choice.Values[0]);
                    placeholders.Add(new(choice.Index, new TextSpan(choiceStart, text.Length - choiceStart), choice.Values[0], choice.Values));
                    break;
            }
        }
    }
}
