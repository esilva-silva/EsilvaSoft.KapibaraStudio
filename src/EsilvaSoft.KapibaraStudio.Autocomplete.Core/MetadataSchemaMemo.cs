using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.Autocomplete.Core;

internal sealed record MetadataSchemaMemo(ConnectionIdentity Connection, string Database, string Collection,
    CollectionSchema? Validator, IReadOnlyList<IndexInfo>? Indexes, CollectionSchema? Sampled,
    IReadOnlyList<CollectionSchema> Local, bool Restricted, CollectionSchema Schema);
