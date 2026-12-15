using System.Collections.Concurrent;
using System.Text;
using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Copilot;
using EsilvaSoft.KapibaraStudio.Testing;
using GitHub.Copilot;
using GitHub.Copilot.Rpc;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests.Copilot;

// Direct document/count/distinct/explain roundtrips were retired with the executable tools.
// No document-query port: an accidental sampling path fails immediately.
internal sealed class SyntheticReads : IMongoMetadataSource
{
    public CopilotProductToolTestRig Rig { get; set; } = null!;
    public ConcurrentDictionary<string, int> Calls { get; } = new(StringComparer.Ordinal);
    private void Record(string name, ConnectionProfile profile)
    {
        Assert.That(profile.Id, Is.EqualTo(Rig.Profile.Id));
        Calls.AddOrUpdate(name, 1, static (_, count) => count + 1);
        Assert.That(Rig.Audit.Events.Count(entry => entry.ToolName == name && entry.Outcome == AgentAuditOutcome.Intent), Is.EqualTo(1));
    }
    public Task<BoundedMetadataResult<string>> ListDatabaseNamesBoundedAsync(ConnectionProfile profile, int maximum,
        CancellationToken cancellationToken)
    {
        Record("list_databases", profile);
        return Task.FromResult(new BoundedMetadataResult<string>(["app", "logs"], false));
    }
    public Task<BoundedMetadataResult<CollectionEntry>> ListCollectionNamesBoundedAsync(ConnectionProfile profile,
        string database, int maximum, CancellationToken cancellationToken)
    {
        Record("list_collections", profile);
        return Task.FromResult(new BoundedMetadataResult<CollectionEntry>([new("items", CollectionKind.Collection)], false));
    }
    public Task<IReadOnlyList<string>> ListDatabaseNamesAsync(ConnectionProfile profile, CancellationToken cancellationToken) => throw new NotSupportedException();
    public Task<IReadOnlyList<CollectionEntry>> ListCollectionNamesAsync(ConnectionProfile profile, string database, CancellationToken cancellationToken) => throw new NotSupportedException();
    public Task<CollectionDefinition?> GetCollectionDefinitionAsync(ConnectionProfile profile, string database, string collection, CancellationToken cancellationToken) => throw new NotSupportedException();
    public Task<IReadOnlyList<IndexInfo>> ListIndexesAsync(ConnectionProfile profile, string database, string collection, CancellationToken cancellationToken) => throw new NotSupportedException();
    public Task<IReadOnlyList<SampledDocument>> SampleSchemaAsync(ConnectionProfile profile, string database, string collection, SchemaSampleOptions options, CancellationToken cancellationToken) => throw new NotSupportedException();
    public Task<ConcreteCollectionSchemaSampleResult> SampleConcreteCollectionSchemaBoundedAsync(ConnectionProfile profile, string database, string collection, SchemaSampleOptions options, int maximumProjectedBytes, CancellationToken cancellationToken) => throw new NotSupportedException();
}
