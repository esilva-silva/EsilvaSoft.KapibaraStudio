using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;
using EsilvaSoft.KapibaraStudio.Testing;
using static EsilvaSoft.KapibaraStudio.Testing.LocalAgentScript;
using ScriptedRuntime = EsilvaSoft.KapibaraStudio.Testing.ScriptedAgentRuntime;
using RegistryFake = EsilvaSoft.KapibaraStudio.Testing.AnnouncedToolsRegistry;
using Step = EsilvaSoft.KapibaraStudio.Testing.ScriptedAgentStep;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class LocalAgentProviderToolLoopTestHarness : IAsyncDisposable
{
    public LocalAgentProviderToolLoopTestHarness(ScriptedRuntime runtime, LocalModelDefinition? model = null, params string[] tools)
    {
        Runtime = runtime;
        Catalog = new CompletionCatalogFake { Validation = new(model ?? AgentModel(), new(LocalModelState.Available, "available")) };
        Models = new LocalAiModelService(Catalog, () => Runtime);
        Autocomplete = new AutocompleteService(Models);
        Registry = new RegistryFake(tools.Length == 0 ? [LocalAgentProviderToolLoopTests.ListDatabases, LocalAgentProviderToolLoopTests.GetIndexes] : tools);
        Provider = new LocalAgentProvider(Models, Autocomplete, Registry);
    }

    public ScriptedRuntime Runtime { get; }
    public CompletionCatalogFake Catalog { get; }
    public LocalAiModelService Models { get; }
    public AutocompleteService Autocomplete { get; }
    public RegistryFake Registry { get; }
    public LocalAgentProvider Provider { get; }

    public AutocompleteSettings Settings { get; init; } = LocalAgentProviderToolLoopTests.Selected;

    public async Task<IAgentSession> StartAsync()
    {
        await Autocomplete.ConfigureAsync(Settings);
        return await Provider.CreateSessionAsync(new(LocalAgentProvider.Id), CancellationToken.None);
    }

    public ValueTask DisposeAsync() => Models.DisposeAsync();
}
