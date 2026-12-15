using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;
using EsilvaSoft.KapibaraStudio.Core;
using MongoDB.Bson;

namespace EsilvaSoft.KapibaraStudio.Infrastructure;

/// <summary>Standalone streaming JSON/NDJSON/CSV parser. It does not open files or connect to MongoDB.</summary>
public static class TransferDocumentParser
{
    public const int MaximumRows = 1_000_000;
    public const int MaximumRecordCharacters = 16 * 1024 * 1024;
    public const int MaximumBsonBytes = 16 * 1024 * 1024;
    public const int MaximumPreviewRows = 20;

    public static async IAsyncEnumerable<TransferParsedRow> ParseAsync(
        TextReader reader,
        TransferImportSchema schema,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(reader);
        schema.Validate();
        var cursor = new BoundedTextCursor(reader);
        var rowCount = 0;

        if (schema.Format == TransferImportFormat.Ndjson)
        {
            while (await cursor.ReadLineAsync(cancellationToken).ConfigureAwait(false) is { } line)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (string.IsNullOrWhiteSpace(line.Value)) continue;
                var document = ParseEjsonDocument(line.Value, line.StartLine);
                EnsureDocumentSize(document, line.StartLine);
                if (++rowCount > MaximumRows)
                    throw Diagnostic(line.StartLine, "*", "row-limit", "A origem excede 1.000.000 de documentos.");
                yield return new TransferParsedRow(line.StartLine, document);
            }
            yield break;
        }

        if (schema.Format == TransferImportFormat.JsonArray)
        {
            while (await cursor.ReadJsonArrayObjectAsync(cancellationToken).ConfigureAwait(false) is { } json)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var document = ParseEjsonDocument(json.Value, json.StartLine);
                EnsureDocumentSize(document, json.StartLine);
                if (++rowCount > MaximumRows)
                    throw Diagnostic(json.StartLine, "*", "row-limit", "A origem excede 1.000.000 de documentos.");
                yield return new TransferParsedRow(json.StartLine, document);
            }
            yield break;
        }

        var columns = schema.Columns ?? throw new InvalidOperationException("Mapeamento CSV ausente após validação.");
        var header = await cursor.ReadCsvRecordAsync(cancellationToken).ConfigureAwait(false)
            ?? throw Diagnostic(1, "*", "missing-header", "CSV não contém cabeçalho.");
        ValidateHeader(header.Fields, columns, header.StartLine);
        var indexes = columns.Select(column => Array.IndexOf(header.Fields, column.SourceColumn)).ToArray();

        while (await cursor.ReadCsvRecordAsync(cancellationToken).ConfigureAwait(false) is { } row)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (row.Fields.Length != header.Fields.Length)
                throw Diagnostic(row.StartLine, "*", "column-count", $"A linha {row.StartLine} tem {row.Fields.Length} coluna(s); o cabeçalho declara {header.Fields.Length}.");

            var document = new BsonDocument();
            for (var index = 0; index < columns.Count; index++)
            {
                var mapping = columns[index];
                document.Add(mapping.TargetField, ConvertCell(row.Fields[indexes[index]], mapping, row.StartLine));
            }
            if (document["_id"].IsBsonNull)
                throw Diagnostic(row.StartLine, "_id", "required-id", $"Linha {row.StartLine}: _id não pode ser nulo.");
            EnsureDocumentSize(document, row.StartLine);
            if (++rowCount > MaximumRows)
                throw Diagnostic(row.StartLine, "*", "row-limit", "A origem excede 1.000.000 de documentos.");
            yield return new TransferParsedRow(row.StartLine, document);
        }
    }

    public static async Task<TransferDocumentPreview> PreviewAsync(
        TextReader reader,
        TransferImportSchema schema,
        CancellationToken cancellationToken = default)
    {
        var types = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
        var sampled = 0;
        var hasMore = false;
        await foreach (var row in ParseAsync(reader, schema, cancellationToken).ConfigureAwait(false))
        {
            if (sampled == MaximumPreviewRows)
            {
                hasMore = true;
                break;
            }
            sampled++;
            foreach (var field in row.Document)
            {
                if (!types.TryGetValue(field.Name, out var observed))
                {
                    if (types.Count == 256)
                        throw Diagnostic(row.Line, field.Name, "field-limit", "A prévia excede 256 campos distintos.");
                    types[field.Name] = observed = new HashSet<string>(StringComparer.Ordinal);
                }
                observed.Add(field.Value.BsonType.ToString());
            }
        }

        IReadOnlyList<TransferPreviewField> fields = schema.Format == TransferImportFormat.Csv
            ? schema.Columns!.Select(mapping => new TransferPreviewField(mapping.TargetField, mapping.Type.ToString(), mapping.SourceColumn)).ToArray()
            : types.Select(pair => new TransferPreviewField(pair.Key, string.Join("/", pair.Value.Order(StringComparer.Ordinal)))).ToArray();
        return new TransferDocumentPreview(
            fields,
            sampled,
            hasMore);
    }

    private static void ValidateHeader(string[] fields, IReadOnlyList<TransferColumnMapping> columns, int line)
    {
        if (fields.Length is 0 or > 256 || fields.Any(string.IsNullOrWhiteSpace)
            || fields.Distinct(StringComparer.Ordinal).Count() != fields.Length
            || fields.Length != columns.Count
            || columns.Any(column => !fields.Contains(column.SourceColumn, StringComparer.Ordinal)))
            throw Diagnostic(line, "*", "mapping-mismatch", "O cabeçalho CSV não corresponde exatamente ao mapeamento; revise nomes, duplicados e colunas ausentes.");
    }

    private static BsonDocument ParseEjsonDocument(string json, int line)
    {
        try
        {
            using var parsed = System.Text.Json.JsonDocument.Parse(json);
            if (parsed.RootElement.ValueKind != System.Text.Json.JsonValueKind.Object)
                throw Diagnostic(line, "*", "expected-object", $"Linha {line}: esperado objeto Extended JSON.");
            var document = BsonDocument.Parse(json);
            if (!document.Contains("_id") || document["_id"].IsBsonNull)
                throw Diagnostic(line, "_id", "required-id", $"Linha {line}: _id é obrigatório e não pode ser nulo.");
            return document;
        }
        catch (TransferRowException) { throw; }
        catch (Exception exception) when (exception is FormatException or BsonException or System.Text.Json.JsonException)
        {
            throw Diagnostic(line, "*", "invalid-ejson", $"Linha {line}: Extended JSON inválido; revise a sintaxe do documento.");
        }
    }

    private static BsonValue ConvertCell(string text, TransferColumnMapping mapping, int line)
    {
        if (text.Length == 0 && mapping.EmptyAsNull) return BsonNull.Value;
        try
        {
            return mapping.Type switch
            {
                TransferFieldType.Text => new BsonString(text),
                TransferFieldType.Boolean => bool.TryParse(text, out var value) ? new BsonBoolean(value) : throw new FormatException(),
                TransferFieldType.Integer32 => int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value) ? new BsonInt32(value) : throw new FormatException(),
                TransferFieldType.Integer64 => long.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value) ? new BsonInt64(value) : throw new FormatException(),
                TransferFieldType.FloatingPoint => double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var value) && double.IsFinite(value) ? new BsonDouble(value) : throw new FormatException(),
                TransferFieldType.Decimal128 => new BsonDecimal128(Decimal128.Parse(text)),
                TransferFieldType.DateTimeUtc => HasExplicitOffset(text)
                    && DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var value)
                    ? new BsonDateTime(value.UtcDateTime) : throw new FormatException(),
                TransferFieldType.ObjectId => ObjectId.TryParse(text, out var value) ? new BsonObjectId(value) : throw new FormatException(),
                TransferFieldType.UuidStandard => Guid.TryParseExact(text, "D", out var value)
                    ? new BsonBinaryData(value, GuidRepresentation.Standard) : throw new FormatException(),
                TransferFieldType.ExtendedJson => BsonDocument.Parse("{\"value\":" + text + "}")["value"],
                _ => throw new FormatException()
            };
        }
        catch (Exception exception) when (exception is FormatException or OverflowException or BsonException or System.Text.Json.JsonException)
        {
            throw Diagnostic(line, mapping.SourceColumn, "invalid-value",
                $"Linha {line}, coluna {mapping.SourceColumn}: valor incompatível com o tipo {mapping.Type}; revise o mapeamento ou a célula.");
        }
    }

    private static bool HasExplicitOffset(string text)
    {
        if (text.EndsWith("Z", StringComparison.OrdinalIgnoreCase)) return true;
        if (text.Length < 6) return false;
        var offset = text.AsSpan(text.Length - 6);
        return (offset[0] is '+' or '-') && char.IsDigit(offset[1]) && char.IsDigit(offset[2])
            && offset[3] == ':' && char.IsDigit(offset[4]) && char.IsDigit(offset[5]);
    }

    private static void EnsureDocumentSize(BsonDocument document, int line)
    {
        if (document.ToBson().Length > MaximumBsonBytes)
            throw Diagnostic(line, "*", "document-too-large", $"Linha {line}: documento excede 16 MiB BSON.");
    }

    internal static TransferRowException Diagnostic(int line, string field, string code, string message) => new(line, field, code, message);
}
