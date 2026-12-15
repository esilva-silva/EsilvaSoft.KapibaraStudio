using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Infrastructure;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using static EsilvaSoft.KapibaraStudio.Testing.LocalAgentScript;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests;

internal sealed class LocalAgentComposedRuntimeTestComposition : IAsyncDisposable
{
    private readonly ConnectionCredentialRecoveryTestWorkspace? _ownedWorkspace;
    private readonly ServiceProvider _provider;

    public LocalAgentComposedRuntimeTestComposition(ScriptedAgentRuntime script, IAutocompleteDiagnostics? diagnostics = null, string? workspacePath = null)
    {
        Script = script;
        if (workspacePath is null)
        {
            _ownedWorkspace = new();
            workspacePath = _ownedWorkspace.Path;
        }
        Directory = Path.GetDirectoryName(workspacePath)!;
        var catalog = new CompletionCatalogFake { Validation = new(AgentModel(maxToolCalls: 4, maxResultBytes: 2048), new(LocalModelState.Available, "available")) };
        var services = new ServiceCollection();
        services.AddKapibaraStudioInfrastructure(workspacePath,
            new AgentPlatformOptions { InProcessToolExposureStage = AgentToolExposureStage.Metadata });
        services.RemoveAll<ILocalAiModelService>();
        services.AddSingleton<ILocalAiModelService>(_ => new LocalAiModelService(catalog, () => script, diagnostics: diagnostics));
        services.AddSingleton<WorkspaceService>();
        services.RemoveAll<IAgentProvider>();
        services.AddSingleton<ObservingLocalProvider>();
        services.AddSingleton<IAgentProvider>(provider => provider.GetRequiredService<ObservingLocalProvider>());
        services.RemoveAll<ISecretStore>();
        services.AddSingleton<ISecretStore, InMemoryProfileSecretStore>();
        services.RemoveAll<IMongoMetadataSource>();
        services.AddSingleton<IMongoMetadataSource>(Metadata);
        _provider = services.BuildServiceProvider();
    }

    public ScriptedAgentRuntime Script { get; }
    public MetadataSpy Metadata { get; } = new();
    public string Directory { get; }
    public T Get<T>() where T : notnull => _provider.GetRequiredService<T>();

    /// <summary>Salva o perfil e as permissões do provider local e devolve o plano efetivo do turno.</summary>
    public async Task<(ConnectionProfile Profile, AgentProviderPermissions Permissions, AgentTurnPlan Plan)> ConfigureAsync(
        bool selectConnection, CancellationToken cancellationToken)
    {
        await Get<IAutocompleteService>().ConfigureAsync(LocalAgentComposedRuntimeTests.Selected, cancellationToken);
        var profile = ConnectionProfile.Create("Fixture privada", "mongodb://fixture.invalid:27017");
        await Get<IConnectionProfileRepository>().SaveAsync(profile, cancellationToken);
        var saved = await Get<IAgentProviderPermissionsRepository>().SaveAsync(AgentProviderPermissions.Default(LocalAgentProvider.Id) with
        {
            ConnectionScope = AgentConnectionScope.Selected,
            SelectedConnectionIds = selectConnection ? [profile.Id] : [],
            EnabledReadTools = [LocalAgentComposedRuntimeTests.ListDatabases],
        }, expectedRevision: 0, cancellationToken);
        Assert.That(saved.Succeeded, Is.True, saved.ErrorCode);
        var plan = AgentModePolicy.Plan(AgentOperationMode.Agent, saved.Value!, LocalAgentComposedRuntimeTests.Platform, requireExternalDestinationConsent: false);
        Assert.That(plan.ProductTools, Does.Contain(LocalAgentComposedRuntimeTests.ListDatabases));
        return (profile, saved.Value!, plan);
    }

    public async Task<List<AgentEvent>> RunTurnAsync(string message, AgentProviderPermissions permissions, AgentTurnPlan plan,
        CancellationToken cancellationToken, string? authorizedContext = null)
    {
        var runtime = Get<IAgentRuntime>();
        var session = await runtime.StartSessionAsync(new AgentSessionOptions(LocalAgentProvider.Id), cancellationToken);
        var events = new List<AgentEvent>();
        try
        {
            var request = new AgentTurnRequest(AgentTurnId.New(), message, "fixture-tab", 0, authorizedContext)
            {
                Plan = plan, Permissions = permissions, ConversationId = Guid.NewGuid(),
            };
            await foreach (var item in runtime.RunTurnAsync(session, request, cancellationToken)) events.Add(item);
        }
        finally
        {
            await runtime.CloseSessionAsync(session, CancellationToken.None);
        }
        return events;
    }

    public async ValueTask DisposeAsync()
    {
        await _provider.DisposeAsync();
        _ownedWorkspace?.Dispose();
    }
}
