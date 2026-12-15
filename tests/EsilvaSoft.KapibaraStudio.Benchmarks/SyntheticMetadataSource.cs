using System.Globalization;
using System.Text;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.Benchmarks;


/// <summary>Metadata of one database with a configurable number of collections; the last collection has the validator unless all do.</summary>
public sealed class SyntheticMetadataSource(int collections, int fields, bool validatorsForAll = false) : IMongoMetadataSource
{
    public IReadOnlyList<string> CollectionNames { get; } = Enumerable.Range(0, collections).Select(index => string.Create(CultureInfo.InvariantCulture, $"colecao{index:D4}")).ToArray();

    public Task<IReadOnlyList<string>> ListDatabaseNamesAsync(ConnectionProfile profile, CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<string>>(["db"]);

    public Task<BoundedMetadataResult<string>> ListDatabaseNamesBoundedAsync(ConnectionProfile profile, int maximum, CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(maximum, 1);
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(new BoundedMetadataResult<string>(["db"], false));
    }

    public Task<IReadOnlyList<CollectionEntry>> ListCollectionNamesAsync(ConnectionProfile profile, string database, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<CollectionEntry>>(CollectionNames.Select(name => new CollectionEntry(name, CollectionKind.Unknown)).ToArray());

    public Task<BoundedMetadataResult<CollectionEntry>> ListCollectionNamesBoundedAsync(ConnectionProfile profile, string database, int maximum, CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(maximum, 1);
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(new BoundedMetadataResult<CollectionEntry>(
            CollectionNames.Take(maximum).Select(name => new CollectionEntry(name, CollectionKind.Unknown)).ToArray(),
            CollectionNames.Count > maximum));
    }

    public Task<CollectionDefinition?> GetCollectionDefinitionAsync(ConnectionProfile profile, string database, string collection, CancellationToken cancellationToken) =>
        Task.FromResult<CollectionDefinition?>(new(collection, CollectionKind.Collection,
            validatorsForAll || collection == CollectionNames[^1] ? SyntheticWorkload.Validator(fields) : null));

    public Task<IReadOnlyList<IndexInfo>> ListIndexesAsync(ConnectionProfile profile, string database, string collection, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<IndexInfo>>([new("_id_", "{\"_id\":1}", "{}", "{}", false, false, "", ""), new("cliente", "{\"Cliente.Id\":1}", "{}", "{}", false, false, "", "")]);

    public Task<IReadOnlyList<SampledDocument>> SampleSchemaAsync(ConnectionProfile profile, string database, string collection, SchemaSampleOptions options, CancellationToken cancellationToken) =>
        Task.FromResult(SyntheticWorkload.Sample(fields));
    public Task<ConcreteCollectionSchemaSampleResult> SampleConcreteCollectionSchemaBoundedAsync(ConnectionProfile profile, string database, string collection, SchemaSampleOptions options, int maximumProjectedBytes, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var sample = SyntheticWorkload.Sample(fields);
        return Task.FromResult(sample.Count > options.Size
            ? new ConcreteCollectionSchemaSampleResult(ConcreteCollectionSchemaSampleStatus.LimitExceeded, [])
            : new ConcreteCollectionSchemaSampleResult(ConcreteCollectionSchemaSampleStatus.Sampled, sample));
    }
}
