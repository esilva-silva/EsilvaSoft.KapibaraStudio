using System.Globalization;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.Application.SchemaLearning;

internal sealed class LearnedSchemaCatalogSourceNamespaceEntry(LearnedSchemaKey key)
{
    public LearnedSchemaKey Key { get; } = key;
    public HydrationState State { get; set; } = HydrationState.Loading;
    public LearnedSchemaSnapshot? Snapshot { get; set; }
    public CollectionSchema? Schema { get; set; }
    public Dictionary<string, LearnedFieldStatistics>? StatsByPath { get; set; }
    public Task? Loading { get; set; }
}
