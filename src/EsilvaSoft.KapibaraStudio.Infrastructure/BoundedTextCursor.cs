using System.Text;

namespace EsilvaSoft.KapibaraStudio.Infrastructure;

internal sealed class BoundedTextCursor(TextReader reader)
{
    private readonly char[] _buffer = new char[4096];
    private int _offset;
    private int _length;
    private int _line = 1;
    private bool _jsonArrayStarted;
    private bool _jsonArrayEnded;
    private bool _jsonArrayAfterComma;

    private async ValueTask<int> PeekAsync(CancellationToken cancellationToken)
    {
        if (_offset < _length) return _buffer[_offset];
        _length = await reader.ReadAsync(_buffer.AsMemory(), cancellationToken).ConfigureAwait(false);
        _offset = 0;
        return _length == 0 ? -1 : _buffer[0];
    }

    private async ValueTask<int> ReadAsync(CancellationToken cancellationToken)
    {
        var character = await PeekAsync(cancellationToken).ConfigureAwait(false);
        if (character < 0) return character;
        _offset++;
        if (character == '\n') _line++;
        return character;
    }

    public async ValueTask<(string Value, int StartLine)?> ReadLineAsync(CancellationToken cancellationToken)
    {
        var line = _line;
        var value = new StringBuilder();
        while (await ReadAsync(cancellationToken).ConfigureAwait(false) is var character && character >= 0)
        {
            if (character == '\n') return (value.ToString().TrimEnd('\r'), line);
            if (value.Length == TransferDocumentParser.MaximumRecordCharacters)
                throw TransferDocumentParser.Diagnostic(line, "*", "record-too-large", $"Linha {line}: registro excede 16 milhões de caracteres.");
            value.Append((char)character);
        }
        return value.Length == 0 ? null : (value.ToString().TrimEnd('\r'), line);
    }

    public async ValueTask<(string Value, int StartLine)?> ReadJsonArrayObjectAsync(CancellationToken cancellationToken)
    {
        if (_jsonArrayEnded) return null;
        if (!_jsonArrayStarted)
        {
            var opening = await ReadNonWhitespaceAsync(cancellationToken).ConfigureAwait(false);
            if (opening.Character != '[')
                throw TransferDocumentParser.Diagnostic(opening.Line, "*", "expected-array", "JSON avulso deve ser um array de documentos.");
            _jsonArrayStarted = true;
        }

        var first = await ReadNonWhitespaceAsync(cancellationToken).ConfigureAwait(false);
        if (first.Character == ']')
        {
            if (_jsonArrayAfterComma)
                throw TransferDocumentParser.Diagnostic(first.Line, "*", "trailing-comma", "O array JSON não pode terminar com vírgula.");
            var trailing = await ReadNonWhitespaceAsync(cancellationToken).ConfigureAwait(false);
            if (trailing.Character >= 0)
                throw TransferDocumentParser.Diagnostic(trailing.Line, "*", "trailing-content", "Há conteúdo após o array JSON.");
            _jsonArrayEnded = true;
            return null;
        }
        if (first.Character < 0)
            throw TransferDocumentParser.Diagnostic(first.Line, "*", "incomplete-array", "O array JSON não foi encerrado.");
        else if (first.Character != '{')
            throw TransferDocumentParser.Diagnostic(first.Line, "*", "expected-object", "Cada item do array JSON precisa ser um documento.");

        var startLine = first.Line;
        var value = new StringBuilder().Append('{');
        var depth = 1;
        var inString = false;
        var escaped = false;
        while (depth > 0)
        {
            var (character, line) = await ReadCharacterAsync(cancellationToken).ConfigureAwait(false);
            if (character < 0)
                throw TransferDocumentParser.Diagnostic(startLine, "*", "incomplete-object", "Um documento do array JSON não foi encerrado.");
            if (value.Length == TransferDocumentParser.MaximumRecordCharacters)
                throw TransferDocumentParser.Diagnostic(startLine, "*", "record-too-large", "Documento JSON excede 16 milhões de caracteres.");
            value.Append((char)character);

            if (inString)
            {
                if (escaped) escaped = false;
                else if (character == '\\') escaped = true;
                else if (character == '"') inString = false;
                continue;
            }
            if (character == '"') inString = true;
            else if (character is '{' or '[') depth++;
            else if (character is '}' or ']') depth--;
            _ = line;
        }

        var separator = await ReadNonWhitespaceAsync(cancellationToken).ConfigureAwait(false);
        if (separator.Character == ']')
        {
            var trailing = await ReadNonWhitespaceAsync(cancellationToken).ConfigureAwait(false);
            if (trailing.Character >= 0)
                throw TransferDocumentParser.Diagnostic(trailing.Line, "*", "trailing-content", "Há conteúdo após o array JSON.");
            _jsonArrayEnded = true;
            _jsonArrayAfterComma = false;
        }
        else if (separator.Character == ',')
        {
            _jsonArrayAfterComma = true;
        }
        else
        {
            throw TransferDocumentParser.Diagnostic(separator.Line, "*", "expected-separator", "Esperado ',' ou ']' após documento JSON.");
        }

        return (value.ToString(), startLine);
    }

    private async ValueTask<(int Character, int Line)> ReadNonWhitespaceAsync(CancellationToken cancellationToken)
    {
        while (true)
        {
            var (character, line) = await ReadCharacterAsync(cancellationToken).ConfigureAwait(false);
            if (character < 0 || !char.IsWhiteSpace((char)character)) return (character, line);
        }
    }

    private async ValueTask<(int Character, int Line)> ReadCharacterAsync(CancellationToken cancellationToken)
    {
        var line = _line;
        return (await ReadAsync(cancellationToken).ConfigureAwait(false), line);
    }

    public async ValueTask<(string[] Fields, int StartLine)?> ReadCsvRecordAsync(CancellationToken cancellationToken)
    {
        var line = _line;
        var fields = new List<string>();
        var value = new StringBuilder();
        var quoted = false;
        var afterQuote = false;
        var any = false;
        var size = 0;
        while (await ReadAsync(cancellationToken).ConfigureAwait(false) is var character && character >= 0)
        {
            any = true;
            if (++size > TransferDocumentParser.MaximumRecordCharacters)
                throw TransferDocumentParser.Diagnostic(line, "*", "record-too-large", $"Linha {line}: registro excede 16 milhões de caracteres.");
            if (quoted)
            {
                if (character == '"')
                {
                    if (await PeekAsync(cancellationToken).ConfigureAwait(false) == '"')
                    {
                        _ = await ReadAsync(cancellationToken).ConfigureAwait(false);
                        value.Append('"');
                    }
                    else { quoted = false; afterQuote = true; }
                }
                else value.Append((char)character);
                continue;
            }
            if (character == ',')
            {
                fields.Add(value.ToString());
                value.Clear();
                afterQuote = false;
                continue;
            }
            if (character is '\n' or '\r')
            {
                if (character == '\r' && await PeekAsync(cancellationToken).ConfigureAwait(false) == '\n')
                    _ = await ReadAsync(cancellationToken).ConfigureAwait(false);
                fields.Add(value.ToString());
                return (fields.ToArray(), line);
            }
            if (character == '"' && value.Length == 0 && !afterQuote)
            {
                quoted = true;
                continue;
            }
            if (afterQuote || character == '"')
                throw TransferDocumentParser.Diagnostic(_line, $"{fields.Count + 1}", "invalid-csv", $"Linha {_line}, coluna {fields.Count + 1}: aspas CSV inválidas.");
            value.Append((char)character);
        }
        if (quoted)
            throw TransferDocumentParser.Diagnostic(line, $"{fields.Count + 1}", "invalid-csv", $"Linha {line}: campo CSV entre aspas não foi fechado.");
        if (!any) return null;
        fields.Add(value.ToString());
        return (fields.ToArray(), line);
    }
}
