using System.Collections.Concurrent;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Infrastructure;

namespace EsilvaSoft.KapibaraStudio.UnitTests.Language;


/// <summary>Records the scope of every remote call; an optional gate holds all calls until released.</summary>
internal sealed class ScopedMetadataSource : IMongoMetadataSource
{
    private readonly ConcurrentQueue<MetadataScope> _calls = new();
    private readonly TaskCompletionSource _gate = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private int _completed;
    public bool Blocked { get; init; }
    public bool IgnoreCancellation { get; init; }
    public Exception? Failure { get; init; }
    public IReadOnlyList<MetadataScope> Calls => _calls.ToArray();
    public int Completed => Volatile.Read(ref _completed);

    public void Release() => _gate.TrySetResult();

    public Task<IReadOnlyList<string>> ListDatabaseNamesAsync(ConnectionProfile profile, CancellationToken cancellationToken) =>
        Call<IReadOnlyList<string>>(MetadataScope.Databases, ["origem"], cancellationToken);
    public Task<BoundedMetadataResult<string>> ListDatabaseNamesBoundedAsync(ConnectionProfile profile, int maximum, CancellationToken cancellationToken) =>
        Call(MetadataScope.Databases, new BoundedMetadataResult<string>(["origem"], false), cancellationToken);
    public Task<IReadOnlyList<CollectionEntry>> ListCollectionNamesAsync(ConnectionProfile profile, string database, CancellationToken cancellationToken) =>
        Call<IReadOnlyList<CollectionEntry>>(MetadataScope.Collections, [new("origem", CollectionKind.Unknown)], cancellationToken);
    public Task<BoundedMetadataResult<CollectionEntry>> ListCollectionNamesBoundedAsync(ConnectionProfile profile, string database, int maximum, CancellationToken cancellationToken) =>
        Call(MetadataScope.Collections, new BoundedMetadataResult<CollectionEntry>([new("origem", CollectionKind.Unknown)], false), cancellationToken);
    public Task<CollectionDefinition?> GetCollectionDefinitionAsync(ConnectionProfile profile, string database, string collection, CancellationToken cancellationToken) =>
        Call<CollectionDefinition?>(MetadataScope.Definition, new(collection, CollectionKind.Collection, """{"$jsonSchema":{"properties":{"Nome":{"bsonType":"string"}}}}"""), cancellationToken);
    public Task<IReadOnlyList<IndexInfo>> ListIndexesAsync(ConnectionProfile profile, string database, string collection, CancellationToken cancellationToken) =>
        Call<IReadOnlyList<IndexInfo>>(MetadataScope.Indexes, [ExplorerMetadataService.ParseIndex("""{"name":"origem_1","key":{"Codigo":1}}""")], cancellationToken);
    public Task<IReadOnlyList<SampledDocument>> SampleSchemaAsync(ConnectionProfile profile, string database, string collection, SchemaSampleOptions options, CancellationToken cancellationToken) =>
        Call<IReadOnlyList<SampledDocument>>(MetadataScope.SampledSchema, [new([new("Amostrado", "string", [], [])])], cancellationToken);
    public Task<ConcreteCollectionSchemaSampleResult> SampleConcreteCollectionSchemaBoundedAsync(ConnectionProfile profile, string database, string collection, SchemaSampleOptions options, int maximumProjectedBytes, CancellationToken cancellationToken) =>
        Call(MetadataScope.SampledSchema, new ConcreteCollectionSchemaSampleResult(
            ConcreteCollectionSchemaSampleStatus.Sampled, [new([new("Amostrado", "string", [], [])])]), cancellationToken);

    private async Task<T> Call<T>(MetadataScope scope, T value, CancellationToken cancellationToken)
    {
        _calls.Enqueue(scope);
        try
        {
            if (Blocked) await (IgnoreCancellation ? _gate.Task : _gate.Task.WaitAsync(cancellationToken));
            if (Failure is { } failure) throw failure;
            return value;
        }
        finally { Interlocked.Increment(ref _completed); }
    }
}
