using System.Buffers;
using System.Buffers.Binary;
using System.Text;
using System.Text.Json;
using System.Security.Cryptography;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Core;
using MongoDB.Bson;
using MongoDB.Bson.IO;
using MongoDB.Bson.Serialization;
using MongoDB.Driver;

namespace EsilvaSoft.KapibaraStudio.Infrastructure;

internal sealed class ExtendedJsonArrayReader(Stream stream, string sourceFile, int maximumDocumentJsonBytes)
{
    private const int BufferSize = 64 * 1024;
    private const byte OpenArray = (byte)'[';
    private readonly byte[] _buffer = new byte[BufferSize];
    private int _offset;
    private int _length;
    private bool _opened;
    private bool _hasDocument;
    private bool _finished;

    public async Task<BsonDocument?> ReadNextAsync(CancellationToken cancellationToken)
    {
        if (_finished) return null;
        if (!_opened)
        {
            var first = await ReadNonWhitespaceAsync(cancellationToken).ConfigureAwait(false);
            if (first == 0xEF)
            {
                if (await ReadRawByteAsync(cancellationToken).ConfigureAwait(false) != 0xBB
                    || await ReadRawByteAsync(cancellationToken).ConfigureAwait(false) != 0xBF)
                    throw InvalidJson("contém preâmbulo UTF-8 inválido");
                first = await ReadNonWhitespaceAsync(cancellationToken).ConfigureAwait(false);
            }
            if (first != OpenArray) throw InvalidJson("deve conter um array JSON na raiz");
            _opened = true;
        }

        var next = await ReadNonWhitespaceAsync(cancellationToken).ConfigureAwait(false);
        if (_hasDocument)
        {
            if (next == (byte)']')
            {
                await EnsureEndOfFileAsync(cancellationToken).ConfigureAwait(false);
                _finished = true;
                return null;
            }
            if (next != (byte)',') throw InvalidJson("contém separador inválido entre documentos");
            _hasDocument = false;
            next = await ReadNonWhitespaceAsync(cancellationToken).ConfigureAwait(false);
            if (next == (byte)']') throw InvalidJson("contém vírgula final inválida");
        }
        else if (next == (byte)']')
        {
            await EnsureEndOfFileAsync(cancellationToken).ConfigureAwait(false);
            _finished = true;
            return null;
        }

        if (next != (byte)'{') throw InvalidJson("contém um item que não é documento BSON");
        var rawDocument = await ReadObjectBytesAsync(cancellationToken).ConfigureAwait(false);
        _hasDocument = true;
        try
        {
            var json = Encoding.UTF8.GetString(rawDocument);
            var bson = BsonSerializer.Deserialize<BsonDocument>(IdentifierRepresentationService.RewriteConstructors(json));
            return bson;
        }
        catch (Exception exception) when (exception is FormatException or JsonException or BsonException)
        {
            throw new ArgumentException($"O arquivo {Path.GetFileName(sourceFile)} contém Extended JSON inválido: {exception.Message}", exception);
        }
    }

    private async Task<byte[]> ReadObjectBytesAsync(CancellationToken cancellationToken)
    {
        var document = new ArrayBufferWriter<byte>(Math.Min(BufferSize, maximumDocumentJsonBytes));
        var first = document.GetSpan(1);
        first[0] = (byte)'{';
        document.Advance(1);
        var depth = 1;
        var inString = false;
        var escaped = false;

        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (_offset == _length && !await FillAsync(cancellationToken).ConfigureAwait(false))
                throw InvalidJson("termina antes do fechamento de um documento");

            var segmentStart = _offset;
            for (; _offset < _length; _offset++)
            {
                var value = _buffer[_offset];
                if (inString)
                {
                    if (escaped) escaped = false;
                    else if (value == (byte)'\\') escaped = true;
                    else if (value == (byte)'"') inString = false;
                }
                else if (value == (byte)'"') inString = true;
                else if (value == (byte)'{') depth++;
                else if (value == (byte)'}') depth--;

                if (depth == 0)
                {
                    AppendDocumentBytes(document, segmentStart, _offset - segmentStart + 1);
                    _offset++;
                    return document.WrittenSpan.ToArray();
                }
            }

            AppendDocumentBytes(document, segmentStart, _length - segmentStart);
        }
    }

    private void AppendDocumentBytes(ArrayBufferWriter<byte> document, int offset, int count)
    {
        if (document.WrittenCount + count > maximumDocumentJsonBytes)
            throw InvalidJson("excede o limite de 32 MiB por documento JSON; reduza o documento antes de importar");
        _buffer.AsSpan(offset, count).CopyTo(document.GetSpan(count));
        document.Advance(count);
    }

    private async Task<byte> ReadNonWhitespaceAsync(CancellationToken cancellationToken)
    {
        while (true)
        {
            if (_offset == _length && !await FillAsync(cancellationToken).ConfigureAwait(false))
                throw InvalidJson("termina antes do fechamento do array JSON");
            var value = _buffer[_offset++];
            if (!IsWhitespace(value)) return value;
        }
    }

    private async Task<byte> ReadRawByteAsync(CancellationToken cancellationToken)
    {
        if (_offset == _length && !await FillAsync(cancellationToken).ConfigureAwait(false))
            throw InvalidJson("termina antes do fechamento do array JSON");
        return _buffer[_offset++];
    }

    private async Task EnsureEndOfFileAsync(CancellationToken cancellationToken)
    {
        while (true)
        {
            if (_offset == _length && !await FillAsync(cancellationToken).ConfigureAwait(false)) return;
            while (_offset < _length)
            {
                var value = _buffer[_offset++];
                if (!IsWhitespace(value))
                    throw InvalidJson("contém conteúdo após o array JSON");
            }
        }
    }

    private async Task<bool> FillAsync(CancellationToken cancellationToken)
    {
        _offset = 0;
        _length = await stream.ReadAsync(_buffer.AsMemory(), cancellationToken).ConfigureAwait(false);
        return _length > 0;
    }

    private static bool IsWhitespace(byte value) =>
        value is (byte)' ' or (byte)'\t' or (byte)'\r' or (byte)'\n';

    private ArgumentException InvalidJson(string detail) =>
        new($"O arquivo {Path.GetFileName(sourceFile)} {detail}.");
}
