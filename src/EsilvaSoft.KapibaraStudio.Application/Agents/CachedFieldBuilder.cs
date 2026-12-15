using System.Buffers;
using System.Text;
using System.Text.Json;
using static EsilvaSoft.KapibaraStudio.Application.Agents.AgentToolRegistry;
using static EsilvaSoft.KapibaraStudio.Application.Agents.AgentToolValidation;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;

/// <summary>Accumulates fields within the count, depth, name and byte limits; anything dropped marks truncation.</summary>
internal sealed class CachedFieldBuilder
{
    private const int MaximumCachedSchemaTypesPerField = 16;
    // Envelope room for the other members of the response.
    private int _bytes = 1_024;

    public List<CachedSchemaField> Fields { get; } = [];
    public bool Truncated { get; private set; }

    /// <returns>False when no further field fits.</returns>
    public bool TryAdd(string path, IEnumerable<(string Type, long Count)> types, string primaryType, double? occurrence)
    {
        if (Fields.Count == MaximumCachedSchemaFields)
        {
            Truncated = true;
            return false;
        }
        if (!IsSafeSchemaText(path, 1_024) || path.Split('.').Length > MaximumCachedSchemaDepth ||
            !IsSafeSchemaText(primaryType, 64))
        {
            Truncated = true;
            return true;
        }
        var typeList = new List<CachedSchemaType>();
        foreach (var (type, count) in types)
        {
            if (typeList.Count == MaximumCachedSchemaTypesPerField || !IsSafeSchemaText(type, 64))
            {
                Truncated = true;
                continue;
            }
            typeList.Add(new CachedSchemaType(type, Math.Max(0, count)));
        }
        var field = new CachedSchemaField(path, typeList, primaryType,
            occurrence is { } value && double.IsFinite(value) ? Math.Clamp(value, 0, 1) : null);
        var size = JsonSerializer.SerializeToUtf8Bytes(field, SessionSerializerOptions).Length + 1;
        if (_bytes + size > MaximumOutputBytes)
        {
            Truncated = true;
            return false;
        }
        _bytes += size;
        Fields.Add(field);
        return true;
    }

    private static bool IsSafeSchemaText(string? value, int maximumLength)
    {
        if (value is not { Length: > 0 } || value.Length > maximumLength || value.Any(char.IsControl)) return false;
        var remaining = value.AsSpan();
        while (!remaining.IsEmpty)
        {
            if (Rune.DecodeFromUtf16(remaining, out _, out var consumed) != OperationStatus.Done) return false;
            remaining = remaining[consumed..];
        }
        return true;
    }
}
