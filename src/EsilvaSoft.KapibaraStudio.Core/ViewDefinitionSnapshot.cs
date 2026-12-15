using System.Text.Json;

namespace EsilvaSoft.KapibaraStudio.Core;

/// <summary>A MongoDB view definition, excluding its source collection's documents.</summary>
public sealed record ViewDefinitionSnapshot(
    string Name,
    string ViewOn,
    string PipelineJson,
    string? CollationJson)
{
    public ViewDefinitionSnapshot Validate()
    {
        CollectionDefinitionSnapshot.ValidateName(Name, nameof(Name));
        CollectionDefinitionSnapshot.ValidateName(ViewOn, nameof(ViewOn));

        try
        {
            using var pipeline = JsonDocument.Parse(PipelineJson);
            if (pipeline.RootElement.ValueKind != JsonValueKind.Array ||
                pipeline.RootElement.EnumerateArray().Any(stage => stage.ValueKind != JsonValueKind.Object))
            {
                throw new ArgumentException("O pipeline da view precisa ser um array de documentos JSON.", nameof(PipelineJson));
            }
        }
        catch (JsonException exception)
        {
            throw new ArgumentException("O pipeline da view não contém JSON válido.", nameof(PipelineJson), exception);
        }

        if (CollationJson is not null)
        {
            CollectionDefinitionSnapshot.ValidateJsonObject(CollationJson, nameof(CollationJson));
        }

        return this;
    }
}
