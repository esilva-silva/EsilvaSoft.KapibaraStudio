using EsilvaSoft.KapibaraStudio.SystemAdapters;
using EsilvaSoft.KapibaraStudio.Infrastructure;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Desktop.Agents;
using EsilvaSoft.KapibaraStudio.Infrastructure.LocalAi;
using EsilvaSoft.KapibaraStudio.Testing;
using EsilvaSoft.KapibaraStudio.UnitTests;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests;

/// <summary>
/// Pacote de agente real apontado por <c>KAPI_AGENT_MODEL</c>; <c>KAPI_AGENT_DEVICE</c> (cpu, gpu ou auto) escolhe o
/// hardware. O registry só anuncia metadados; os testes devolvem resultados sintéticos, sem MongoDB.
/// </summary>
internal sealed class LocalAgentProviderModelIntegrationTestsRealAgent : IAsyncDisposable
{
    private readonly LocalAiModelService _models;

    private LocalAgentProviderModelIntegrationTestsRealAgent(LocalAiModelService models, LocalAgentProvider provider, AnnouncedToolsRegistry tools)
    {
        _models = models;
        Provider = provider;
        Tools = tools;
    }

    public LocalAgentProvider Provider { get; }
    public AnnouncedToolsRegistry Tools { get; }

    public static async Task<LocalAgentProviderModelIntegrationTestsRealAgent> StartAsync(bool lite = false)
    {
        var path = Environment.GetEnvironmentVariable(LocalAgentProviderModelIntegrationTests.AgentModelVariable);
        if (string.IsNullOrEmpty(path)) Assert.Ignore(LocalAgentProviderModelIntegrationTests.AgentModelVariable + " não definido: sem pacote de agente real.");
        var acceleration = (Environment.GetEnvironmentVariable("KAPI_AGENT_DEVICE") ?? "auto").ToLowerInvariant() switch
        {
            "cpu" => AiAccelerationMode.Cpu, "gpu" => AiAccelerationMode.Gpu, _ => AiAccelerationMode.Auto,
        };
        var catalog = new LocalModelCatalog(fileAccess: new LocalModelFileAccess(), workspacePaths: new LocalWorkspacePathResolver());
        var validation = await catalog.ValidateAsync(path!);
        Assert.That(validation.Model, Is.Not.Null, "O pacote apontado não é válido: " + validation.Status.Message);
        var stages = lite ? new LocalAgentProviderModelIntegrationTestsModelStages() : null;
        var models = new LocalAiModelService(catalog,
            () => new OnnxLocalModelRuntime(stages, fileAccess: new LocalModelFileAccess()), diagnostics: stages);
        var dew = validation.Model!.Metadata?.IsDew12 == true;
        var device = Environment.GetEnvironmentVariable("KAPI_DEW_DEVICE") ?? "";
        if (dew && acceleration == AiAccelerationMode.Gpu && device.Length == 0)
            device = new DxgiGpuMemoryBudgetProbe().Enumerate() is [var first, ..] ? first.DeviceKey : "missing";
        var autocomplete = new AutocompleteService(models);
        await autocomplete.ConfigureAsync(new AutocompleteSettings
        {
            ModelDirectory = dew ? Path.GetDirectoryName(path!)! : "",
            ChatModel = dew ? Path.GetFileName(path!) : "",
            AgentProfile = dew ? "nano" : "",
            DewDevice = dew && acceleration == AiAccelerationMode.Cpu ? "cpu" : device,
            ModelPath = dew ? "" : path!, Acceleration = acceleration, AiTimeoutMilliseconds = 60_000,
            ContextTokens = validation.Model!.Metadata?.RecommendedContextTokens ?? 8192,
        });
        var tools = new AnnouncedToolsRegistry(LocalAgentProviderModelIntegrationTests.ListDatabases, LocalAgentProviderModelIntegrationTests.ListCollections, AgentProductToolNames.ProposeFileEdit,
            AgentProductToolNames.GetQueryResults, AgentProductToolNames.GetWorkspaceContext);
        if (lite) Assert.That(validation.Model.Metadata?.AgentProfile?.Id, Is.EqualTo("lite"));
        var provider = new LocalAgentProvider(models, autocomplete, tools, dew
            ? new LocalAgentProfileCoordinator(models, new DxgiGpuMemoryBudgetProbe(), new SystemMemoryProbe()) : null);
        var availability = await provider.GetAvailabilityAsync();
        Assert.That(availability.Capabilities.ToolCalling, Is.True, "O pacote não é servido como agente: " + availability.Reason);
        return new LocalAgentProviderModelIntegrationTestsRealAgent(models, provider, tools);
    }

    public ValueTask DisposeAsync()
    {
        if (_models.Status.DewRoute is { } route)
            TestContext.Progress.WriteLine($"Dew {route.Name} context={route.ContextTokens} reason={route.Reason}");
        return _models.DisposeAsync();
    }
}
