using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Application.Agents.Broker;
using EsilvaSoft.KapibaraStudio.Application.SchemaLearning;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;


namespace EsilvaSoft.KapibaraStudio.Testing;

/// <summary>Only <see cref="MetadataAccess.Peek"/> reads are allowed; any other access fails the test.</summary>
internal sealed class AgentSessionMetadataCacheFake : IMetadataCache
{
    public CollectionSchema? Schema { get; set; }
    public int Reads { get; private set; }
    public MetadataAccess? LastAccess { get; private set; }
    public int ForbiddenCalls { get; private set; }
    public bool IsConnectedValue { get; set; } = true;

    public event EventHandler<MetadataChangedEventArgs>? Changed { add { } remove { } }
    public bool IsConnected(ConnectionIdentity connection) => IsConnectedValue;
    public void Connect(ConnectionProfile profile) => ForbiddenCalls++;
    public void Disconnect(Guid profileId) => ForbiddenCalls++;
    public void SetSchemaSamplingAllowed(Guid profileId, bool allowed) => ForbiddenCalls++;
    public IReadOnlyCollection<Guid> SchemaSamplingProfiles => [];
    public MetadataView<IReadOnlyList<string>> GetDatabases(ConnectionIdentity connection, MetadataAccess access = MetadataAccess.LoadIfNeeded) => Forbidden<IReadOnlyList<string>>();
    public MetadataView<IReadOnlyList<CollectionEntry>> GetCollections(ConnectionIdentity connection, string database, MetadataAccess access = MetadataAccess.LoadIfNeeded) => Forbidden<IReadOnlyList<CollectionEntry>>();
    public MetadataView<CollectionMetadata> GetDefinition(ConnectionIdentity connection, string database, string collection, MetadataAccess access = MetadataAccess.LoadIfNeeded) => Forbidden<CollectionMetadata>();
    public MetadataView<IReadOnlyList<IndexInfo>> GetIndexes(ConnectionIdentity connection, string database, string collection, MetadataAccess access = MetadataAccess.LoadIfNeeded) => Forbidden<IReadOnlyList<IndexInfo>>();

    public MetadataView<CollectionSchema> GetSampledSchema(ConnectionIdentity connection, string database, string collection,
        MetadataAccess access = MetadataAccess.LoadIfNeeded)
    {
        Reads++;
        LastAccess = access;
        return new MetadataView<CollectionSchema>(Schema, Schema is null ? MetadataFreshness.Unknown : MetadataFreshness.Fresh,
            Schema is null ? null : DateTimeOffset.UtcNow, false);
    }

    public void PutDatabases(ConnectionProfile profile, IReadOnlyList<string> databases) => ForbiddenCalls++;
    public void PutCollections(ConnectionProfile profile, string database, IReadOnlyList<string> collections) => ForbiddenCalls++;
    public void PutIndexes(ConnectionProfile profile, string database, string collection, IReadOnlyList<IndexInfo> indexes) => ForbiddenCalls++;
    public Task RefreshAsync(MetadataKey key, CancellationToken cancellationToken = default) { ForbiddenCalls++; return Task.CompletedTask; }
    public Task<CollectionSchema> SampleSchemaAsync(ConnectionProfile profile, string database, string collection,
        SchemaSampleOptions? options = null, CancellationToken cancellationToken = default)
    {
        ForbiddenCalls++;
        throw new InvalidOperationException("Amostragem proibida.");
    }
    public void Invalidate(MetadataInvalidation invalidation) => ForbiddenCalls++;
    public IReadOnlyList<MetadataNamespace> SnapshotNamespaces(int maximum) => [];

    private MetadataView<T> Forbidden<T>() where T : class
    {
        ForbiddenCalls++;
        return new MetadataView<T>(null, MetadataFreshness.Unknown, null, false);
    }
}
