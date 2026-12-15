using System.Globalization;
using System.Text;

namespace EsilvaSoft.KapibaraStudio.Autocomplete.Core.Completion;

internal sealed class SnippetTemplateParser(string source)
{
    private int _position;

    public List<SnippetTemplatePart> Parse()
    {
        var parts = ParseParts(false);
        if (_position != source.Length) Fail("texto após o fim do snippet");
        return parts;
    }

    private List<SnippetTemplatePart> ParseParts(bool stopAtCloseBrace)
    {
        var parts = new List<SnippetTemplatePart>();
        var literal = new StringBuilder();
        while (_position < source.Length)
        {
            var character = source[_position];
            if (stopAtCloseBrace && character == '}') break;
            if (character == '$')
            {
                AddLiteral(parts, literal);
                parts.Add(ParseDollar());
                continue;
            }
            if (character == '\\')
            {
                literal.Append(ParseEscape());
                continue;
            }
            literal.Append(character);
            _position++;
        }
        AddLiteral(parts, literal);
        return parts;
    }

    private SnippetTemplatePart ParseDollar()
    {
        var dollar = _position++;
        if (_position == source.Length) FailAt(dollar, "cifrão sem placeholder");
        if (char.IsAsciiDigit(source[_position])) return new SnippetTabStopPart(ParseIndex());
        if (source[_position] != '{') FailAt(dollar, "placeholder deve usar um índice numérico");
        _position++;
        if (_position == source.Length || !char.IsAsciiDigit(source[_position])) Fail("placeholder sem índice numérico");
        var index = ParseIndex();
        if (_position == source.Length) Fail("placeholder sem fechamento");
        return source[_position] switch
        {
            '}' => CloseTabStop(index),
            ':' => ParsePlaceholder(index),
            '|' => ParseChoice(index),
            _ => throw Error("separador de placeholder inválido")
        };
    }

    private SnippetTabStopPart CloseTabStop(int index)
    {
        _position++;
        return new SnippetTabStopPart(index);
    }

    private SnippetPlaceholderPart ParsePlaceholder(int index)
    {
        _position++;
        var content = ParseParts(true);
        if (_position == source.Length) Fail("placeholder sem fechamento");
        _position++;
        return new SnippetPlaceholderPart(index, content);
    }

    private SnippetChoicePart ParseChoice(int index)
    {
        _position++;
        var choices = new List<string>();
        var choice = new StringBuilder();
        while (_position < source.Length)
        {
            var character = source[_position++];
            if (character == '\\')
            {
                if (_position == source.Length) Fail("escape incompleto na escolha");
                var escaped = source[_position++];
                if (escaped is not ('\\' or '$' or '}' or ',' or '|')) Fail("escape inválido na escolha");
                choice.Append(escaped);
                continue;
            }
            if (character == ',')
            {
                AddChoice(choices, choice);
                continue;
            }
            if (character == '|' && _position < source.Length && source[_position] == '}')
            {
                AddChoice(choices, choice);
                _position++;
                return new SnippetChoicePart(index, choices);
            }
            choice.Append(character);
        }
        throw Error("escolha sem fechamento '|}'");
    }

    private char ParseEscape()
    {
        var slash = _position++;
        if (_position == source.Length) FailAt(slash, "escape incompleto");
        var escaped = source[_position++];
        if (escaped is not ('\\' or '$' or '}')) FailAt(slash, "escape inválido");
        return escaped;
    }

    private int ParseIndex()
    {
        var start = _position;
        while (_position < source.Length && char.IsAsciiDigit(source[_position])) _position++;
        var value = source[start.._position];
        if (value.Length > 1 && value[0] == '0') FailAt(start, "índice não pode ter zero à esquerda");
        if (!int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var index)) FailAt(start, "índice fora do intervalo");
        return index;
    }

    private static void AddLiteral(List<SnippetTemplatePart> parts, StringBuilder literal)
    {
        if (literal.Length == 0) return;
        parts.Add(new SnippetTextPart(literal.ToString()));
        literal.Clear();
    }

    private void AddChoice(List<string> choices, StringBuilder choice)
    {
        if (choice.Length == 0) Fail("escolha vazia");
        choices.Add(choice.ToString());
        choice.Clear();
    }

    private FormatException Error(string message) => new($"Snippet inválido na posição {_position}: {message}.");
    private void Fail(string message) => throw Error(message);
    private static void FailAt(int position, string message) => throw new FormatException($"Snippet inválido na posição {position}: {message}.");
}
