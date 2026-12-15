using System.Runtime.CompilerServices;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NUnit.Framework;
using System.Text.Json;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Tests;

internal sealed class MetadataAccessSpy : IMongoMetadataSource
{
    public int ListDatabaseNamesCalls { get; private set; }

    public Task<BoundedMetadataResult<string>> ListDatabaseNamesBoundedAsync(ConnectionProfile profile,
        int maximum, CancellationToken cancellationToken)
    {
        ListDatabaseNamesCalls++;
        return Task.FromResult(new BoundedMetadataResult<string>([], false));
    }

    public Task<IReadOnlyList<string>> ListDatabaseNamesAsync(ConnectionProfile profile, CancellationToken cancellationToken) =>
        throw new NotSupportedException();

    public Task<IReadOnlyList<CollectionEntry>> ListCollectionNamesAsync(ConnectionProfile profile, string database,
        CancellationToken cancellationToken) => throw new NotSupportedException();

    public Task<BoundedMetadataResult<CollectionEntry>> ListCollectionNamesBoundedAsync(ConnectionProfile profile,
        string database, int maximum, CancellationToken cancellationToken) => throw new NotSupportedException();

    public Task<CollectionDefinition?> GetCollectionDefinitionAsync(ConnectionProfile profile, string database,
        string collection, CancellationToken cancellationToken) => throw new NotSupportedException();

    public Task<IReadOnlyList<IndexInfo>> ListIndexesAsync(ConnectionProfile profile, string database,
        string collection, CancellationToken cancellationToken) => throw new NotSupportedException();

    public Task<IReadOnlyList<SampledDocument>> SampleSchemaAsync(ConnectionProfile profile, string database,
        string collection, SchemaSampleOptions options, CancellationToken cancellationToken) => throw new NotSupportedException();

    public Task<ConcreteCollectionSchemaSampleResult> SampleConcreteCollectionSchemaBoundedAsync(ConnectionProfile profile,
        string database, string collection, SchemaSampleOptions options, int maximumProjectedBytes,
        CancellationToken cancellationToken) => throw new NotSupportedException();
}
