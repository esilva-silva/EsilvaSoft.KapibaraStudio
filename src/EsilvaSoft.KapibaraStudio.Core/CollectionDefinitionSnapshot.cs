using System.Text.Json;

namespace EsilvaSoft.KapibaraStudio.Core;

/// <summary>Portable options, validator and indexes for one collection.</summary>
public sealed record CollectionDefinitionSnapshot(
    string Name,
    string OptionsJson,
    CollectionValidationInfo? Validation,
    IReadOnlyList<IndexDefinitionSnapshot> Indexes)
{
    public CollectionDefinitionSnapshot Validate()
    {
        ValidateName(Name, nameof(Name));
        ValidateJsonObject(OptionsJson, nameof(OptionsJson));
        ArgumentNullException.ThrowIfNull(Indexes);
        Validation?.Validate();

        var names = new HashSet<string>(StringComparer.Ordinal);
        foreach (var index in Indexes)
        {
            index.Validate();
            if (!names.Add(index.Name))
            {
                throw new ArgumentException("A definição contém nomes de índice duplicados.", nameof(Indexes));
            }
        }

        return this;
    }

    internal static void ValidateName(string? name, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(name) || name.StartsWith("system.", StringComparison.OrdinalIgnoreCase) ||
            name.Contains('.') || name.Contains('$') ||
            name.Contains('\0'))
        {
            throw new ArgumentException("O nome da definição está vazio ou pertence a um namespace protegido.", parameterName);
        }
    }

    internal static void ValidateJsonObject(string? json, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            throw new ArgumentException("A definição JSON é obrigatória.", parameterName);
        }

        try
        {
            using var document = JsonDocument.Parse(json);
            if (document.RootElement.ValueKind != JsonValueKind.Object)
            {
                throw new ArgumentException("A definição precisa ser um documento JSON.", parameterName);
            }
        }
        catch (JsonException exception)
        {
            throw new ArgumentException("A definição não contém JSON válido.", parameterName, exception);
        }
    }
}
