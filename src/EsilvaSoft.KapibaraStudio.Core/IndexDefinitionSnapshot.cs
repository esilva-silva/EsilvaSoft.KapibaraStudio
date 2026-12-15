using System.Text.Json;

namespace EsilvaSoft.KapibaraStudio.Core;

/// <summary>Index key pattern and portable options in Extended JSON form.</summary>
public sealed record IndexDefinitionSnapshot(string Name, string KeysJson, string OptionsJson)
{
    public IndexDefinitionSnapshot Validate()
    {
        if (string.IsNullOrWhiteSpace(Name) || Name.Contains('\0'))
        {
            throw new ArgumentException("O nome do índice está vazio ou contém caractere inválido.", nameof(Name));
        }

        CollectionDefinitionSnapshot.ValidateJsonObject(KeysJson, nameof(KeysJson));
        CollectionDefinitionSnapshot.ValidateJsonObject(OptionsJson, nameof(OptionsJson));

        using var keys = JsonDocument.Parse(KeysJson);
        if (!keys.RootElement.EnumerateObject().Any())
        {
            throw new ArgumentException("As chaves do índice não podem estar vazias.", nameof(KeysJson));
        }

        return this;
    }
}
