using System.Diagnostics;
using System.Text;
using System.Text.Json;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Media.Imaging;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Desktop;
using EsilvaSoft.KapibaraStudio.Desktop.Agents;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;
using EsilvaSoft.KapibaraStudio.Infrastructure;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;
using EsilvaSoft.KapibaraStudio.Testing;
using EsilvaSoft.KapibaraStudio.UnitTests;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using static EsilvaSoft.KapibaraStudio.Testing.LocalAgentScript;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests;

internal sealed class MetadataSpy : IMongoMetadataSource
{
    public IReadOnlyList<string> Databases { get; set; } = [];
    public int ListDatabaseNamesCalls { get; private set; }
    public int TotalCalls { get; private set; }

    public Task<BoundedMetadataResult<string>> ListDatabaseNamesBoundedAsync(ConnectionProfile profile, int maximum,
        CancellationToken cancellationToken)
    {
        ListDatabaseNamesCalls++;
        TotalCalls++;
        return Task.FromResult(new BoundedMetadataResult<string>(Databases, false));
    }

    private T Unexpected<T>() { TotalCalls++; throw new NotSupportedException("Leitura não prevista neste cenário."); }

    public Task<IReadOnlyList<string>> ListDatabaseNamesAsync(ConnectionProfile profile, CancellationToken cancellationToken) =>
        Unexpected<Task<IReadOnlyList<string>>>();
    public Task<IReadOnlyList<CollectionEntry>> ListCollectionNamesAsync(ConnectionProfile profile, string database,
        CancellationToken cancellationToken) => Unexpected<Task<IReadOnlyList<CollectionEntry>>>();
    public Task<BoundedMetadataResult<CollectionEntry>> ListCollectionNamesBoundedAsync(ConnectionProfile profile, string database,
        int maximum, CancellationToken cancellationToken) => Unexpected<Task<BoundedMetadataResult<CollectionEntry>>>();
    public Task<CollectionDefinition?> GetCollectionDefinitionAsync(ConnectionProfile profile, string database, string collection,
        CancellationToken cancellationToken) => Unexpected<Task<CollectionDefinition?>>();
    public Task<IReadOnlyList<IndexInfo>> ListIndexesAsync(ConnectionProfile profile, string database, string collection,
        CancellationToken cancellationToken) => Unexpected<Task<IReadOnlyList<IndexInfo>>>();
    public Task<IReadOnlyList<SampledDocument>> SampleSchemaAsync(ConnectionProfile profile, string database, string collection,
        SchemaSampleOptions options, CancellationToken cancellationToken) => Unexpected<Task<IReadOnlyList<SampledDocument>>>();
    public Task<ConcreteCollectionSchemaSampleResult> SampleConcreteCollectionSchemaBoundedAsync(ConnectionProfile profile,
        string database, string collection, SchemaSampleOptions options, int maximumProjectedBytes,
        CancellationToken cancellationToken) => Unexpected<Task<ConcreteCollectionSchemaSampleResult>>();
}
