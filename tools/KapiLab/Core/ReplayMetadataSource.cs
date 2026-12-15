using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.KapiLab.Cli;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;

internal sealed class ReplayMetadataSource : IMongoMetadataSource
{
    public int DatabaseCalls { get; private set; }

    public Task<BoundedMetadataResult<string>> ListDatabaseNamesBoundedAsync(ConnectionProfile profile, int maximum,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        DatabaseCalls++;
        return Task.FromResult(new BoundedMetadataResult<string>([], false));
    }

    public Task<IReadOnlyList<string>> ListDatabaseNamesAsync(ConnectionProfile profile, CancellationToken cancellationToken) =>
        Task.FromException<IReadOnlyList<string>>(new InvalidOperationException("Replay metadata must use the bounded API."));
    public Task<IReadOnlyList<CollectionEntry>> ListCollectionNamesAsync(ConnectionProfile profile, string database, CancellationToken cancellationToken) =>
        Task.FromException<IReadOnlyList<CollectionEntry>>(new InvalidOperationException("Tool outside replay allowlist."));
    public Task<BoundedMetadataResult<CollectionEntry>> ListCollectionNamesBoundedAsync(ConnectionProfile profile, string database, int maximum, CancellationToken cancellationToken) =>
        Task.FromException<BoundedMetadataResult<CollectionEntry>>(new InvalidOperationException("Tool outside replay allowlist."));
    public Task<CollectionDefinition?> GetCollectionDefinitionAsync(ConnectionProfile profile, string database, string collection, CancellationToken cancellationToken) =>
        Task.FromException<CollectionDefinition?>(new InvalidOperationException("Tool outside replay allowlist."));
    public Task<IReadOnlyList<IndexInfo>> ListIndexesAsync(ConnectionProfile profile, string database, string collection, CancellationToken cancellationToken) =>
        Task.FromException<IReadOnlyList<IndexInfo>>(new InvalidOperationException("Tool outside replay allowlist."));
    public Task<IReadOnlyList<SampledDocument>> SampleSchemaAsync(ConnectionProfile profile, string database, string collection, SchemaSampleOptions options, CancellationToken cancellationToken) =>
        Task.FromException<IReadOnlyList<SampledDocument>>(new InvalidOperationException("Tool outside replay allowlist."));
    public Task<ConcreteCollectionSchemaSampleResult> SampleConcreteCollectionSchemaBoundedAsync(ConnectionProfile profile,
        string database, string collection, SchemaSampleOptions options, int maximumProjectedBytes, CancellationToken cancellationToken) =>
        Task.FromException<ConcreteCollectionSchemaSampleResult>(new InvalidOperationException("Tool outside replay allowlist."));
}
