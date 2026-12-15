using System.Text;
using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class StubMetadataSource : IMongoMetadataSource
{
    public IReadOnlyList<string> Databases { get; init; } = [];
    public IReadOnlyList<CollectionEntry> Collections { get; init; } = [];
    public bool Fail { get; init; }
    public bool Overflow { get; init; }
    public Func<CancellationToken, Task<IReadOnlyList<string>>>? DatabaseHandler { get; init; }
    public Func<CancellationToken, Task<IReadOnlyList<CollectionEntry>>>? CollectionHandler { get; init; }
    public int DatabaseCalls { get; private set; }
    public int CollectionCalls { get; private set; }
    public int BoundedDatabaseCalls { get; private set; }
    public int BoundedCollectionCalls { get; private set; }
    public Task<IReadOnlyList<string>> ListDatabaseNamesAsync(ConnectionProfile profile, CancellationToken cancellationToken)
    {
        DatabaseCalls++;
        if (DatabaseHandler is { } handler) return handler(cancellationToken);
        if (Fail) throw new IOException("source secret");
        return Task.FromResult(Databases);
    }
    public async Task<BoundedMetadataResult<string>> ListDatabaseNamesBoundedAsync(ConnectionProfile profile, int maximum, CancellationToken cancellationToken)
    {
        BoundedDatabaseCalls++;
        var items = await ListDatabaseNamesAsync(profile, cancellationToken);
        return new(items.Take(maximum).ToArray(), Overflow || items.Count > maximum);
    }
    public Task<IReadOnlyList<CollectionEntry>> ListCollectionNamesAsync(ConnectionProfile profile, string database, CancellationToken cancellationToken)
    {
        CollectionCalls++;
        if (CollectionHandler is { } handler) return handler(cancellationToken);
        if (Fail) throw new IOException("source secret");
        return Task.FromResult(Collections);
    }
    public async Task<BoundedMetadataResult<CollectionEntry>> ListCollectionNamesBoundedAsync(ConnectionProfile profile, string database, int maximum, CancellationToken cancellationToken)
    {
        BoundedCollectionCalls++;
        var items = await ListCollectionNamesAsync(profile, database, cancellationToken);
        return new(items.Take(maximum).ToArray(), Overflow || items.Count > maximum);
    }
    public Task<CollectionDefinition?> GetCollectionDefinitionAsync(ConnectionProfile profile, string database, string collection, CancellationToken cancellationToken) => throw new NotSupportedException();
    public Task<IReadOnlyList<IndexInfo>> ListIndexesAsync(ConnectionProfile profile, string database, string collection, CancellationToken cancellationToken) => throw new NotSupportedException();
    public Task<IReadOnlyList<SampledDocument>> SampleSchemaAsync(ConnectionProfile profile, string database, string collection, SchemaSampleOptions options, CancellationToken cancellationToken) => throw new NotSupportedException();
    public Task<ConcreteCollectionSchemaSampleResult> SampleConcreteCollectionSchemaBoundedAsync(ConnectionProfile profile, string database, string collection, SchemaSampleOptions options, int maximumProjectedBytes, CancellationToken cancellationToken) => throw new NotSupportedException();
}
