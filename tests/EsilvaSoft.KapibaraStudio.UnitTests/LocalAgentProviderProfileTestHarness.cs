using System.Text;
using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;
using EsilvaSoft.KapibaraStudio.Testing;
using static EsilvaSoft.KapibaraStudio.Testing.LocalAgentScript;
using ScriptedRuntime = EsilvaSoft.KapibaraStudio.Testing.ScriptedAgentRuntime;
using Step = EsilvaSoft.KapibaraStudio.Testing.ScriptedAgentStep;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class LocalAgentProviderProfileTestHarness : IAsyncDisposable
{
    public LocalAgentProviderProfileTestHarness(ScriptedRuntime runtime, GpuBudgetResult budget, AutocompleteSettings settings, params AgentModelProfile[] installed)
    {
        Runtime = runtime;
        Catalog = new FolderCatalog(installed);
        Clock = new ManualTimeProvider();
        Models = new LocalAiModelService(Catalog, () => Runtime, timeProvider: Clock);
        Autocomplete = new AutocompleteService(Models);
        Profiles = new LocalAgentProfileCoordinator(Models, new FixedBudget(budget), new FixedRam(32 * LocalAgentProviderProfileTests.GiB));
        Provider = new LocalAgentProvider(Models, Autocomplete, new AnnouncedToolsRegistry(LocalAgentProviderProfileTests.ListDatabases), Profiles);
        Settings = settings;
    }

    public ScriptedRuntime Runtime { get; }
    public FolderCatalog Catalog { get; }
    public ManualTimeProvider Clock { get; }
    public LocalAiModelService Models { get; }
    public AutocompleteService Autocomplete { get; }
    public LocalAgentProfileCoordinator Profiles { get; }
    public LocalAgentProvider Provider { get; }
    public AutocompleteSettings Settings { get; }

    public async Task<IAgentSession> StartAsync()
    {
        await Autocomplete.ConfigureAsync(Settings);
        return await Provider.CreateSessionAsync(new(LocalAgentProvider.Id), CancellationToken.None);
    }

    public ValueTask DisposeAsync() => Models.DisposeAsync();
}
