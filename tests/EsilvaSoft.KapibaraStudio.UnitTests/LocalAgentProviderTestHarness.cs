using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class LocalAgentProviderTestHarness : IAsyncDisposable
{
    public LocalAgentProviderTestHarness(AutocompleteSettings? settings = null, CompletionCatalogFake? catalog = null, StreamingRuntimeFake? runtime = null)
    {
        Runtime = runtime ?? new StreamingRuntimeFake();
        Catalog = catalog ?? new CompletionCatalogFake();
        Models = new LocalAiModelService(Catalog, () => Runtime);
        Autocomplete = new AutocompleteService(Models);
        Settings = settings ?? LocalAgentProviderTests.Selected;
        Provider = new LocalAgentProvider(Models, Autocomplete);
    }

    public StreamingRuntimeFake Runtime { get; }
    public CompletionCatalogFake Catalog { get; }
    public LocalAiModelService Models { get; }
    public AutocompleteService Autocomplete { get; }
    public AutocompleteSettings Settings { get; }
    public LocalAgentProvider Provider { get; }

    public async Task<IAgentSession> StartAsync()
    {
        await Autocomplete.ConfigureAsync(Settings);
        return await Provider.CreateSessionAsync(new(LocalAgentProvider.Id), CancellationToken.None);
    }

    public ValueTask DisposeAsync() => Models.DisposeAsync();
}
