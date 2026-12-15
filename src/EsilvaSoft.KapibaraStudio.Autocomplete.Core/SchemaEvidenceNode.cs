using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.Autocomplete.Core;

internal sealed class SchemaEvidenceNode(string name, string path, long sequence)
{
    private const int MaximumEnumLiterals = 16;
    private const int MaximumEnumLength = 64;

    public string Name { get; } = name;
    public string Path { get; } = path;
    public long Sequence { get; } = sequence;
    public Dictionary<string, int> Types { get; } = new(StringComparer.Ordinal);
    public Dictionary<string, SchemaEvidenceNode> Children { get; } = new(StringComparer.Ordinal);
    public List<string>? Enum { get; private set; }
    public FieldTraits Flags { get; set; }
    public EvidenceSources Evidence { get; set; }
    public int Occurrences { get; set; }

    public void AddType(string type, int count = 1) => Types[type] = Types.GetValueOrDefault(type) + count;

    public void AddEnum(JsonElement literals)
    {
        foreach (var literal in literals.EnumerateArray())
            if (literal.ValueKind == JsonValueKind.String) AddEnum(literal.GetString()!);
    }

    public void AddEnum(string literal)
    {
        // Declared schema literals only; secrets recognizable by the privacy filter never enter the catalog.
        if (literal.Length > MaximumEnumLength || CompletionPrivacy.ContainsSensitiveText(literal)) return;
        Enum ??= [];
        if (Enum.Count >= MaximumEnumLiterals || Enum.Contains(literal, StringComparer.Ordinal)) return;
        Enum.Add(literal);
        Flags |= FieldTraits.Enum;
    }
}
