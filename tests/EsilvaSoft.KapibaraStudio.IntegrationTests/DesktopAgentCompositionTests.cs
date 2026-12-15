using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Application.Agents.Broker;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Desktop.Agents;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;
using EsilvaSoft.KapibaraStudio.Infrastructure;
using EsilvaSoft.KapibaraStudio.Infrastructure.Agents;
using EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Anthropic;
using EsilvaSoft.KapibaraStudio.Infrastructure.Agents.OpenAi;
using EsilvaSoft.KapibaraStudio.Infrastructure.LocalAi;
using Microsoft.Extensions.DependencyInjection;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests;

/// <summary>
/// P7-L06-WIRING: composes the container the same way the Desktop composition root does at startup — providers
/// registered, no key in the vault, no network, no local model loaded and no MCP broker — and proves the invariants
/// the lote depends on: the IDE resolves cleanly (AC-15/DEG-01), a brand-new provider needs no special-cased code to
/// appear (AC-09), and only the composition root touches provider SDK types (covered by
/// <c>AgentArchitectureTests</c>, AC-04).
/// </summary>
[TestFixture]
[Category("Integration")]
[NonParallelizable]
public sealed class DesktopAgentCompositionTests
{
    private static readonly string[] DefaultMetadataTools =
        ["list_connections", "list_databases", "list_collections", "get_indexes"];

    /// <summary>
    /// Same calls <c>App.axaml.cs</c> makes, minus the two Desktop-only view-model registrations that need a live
    /// Avalonia window; <see cref="InMemoryProfileSecretStore"/> stands in for an OS vault with nothing stored in it
    /// (DEG-01's "sem cofre com chaves"), so the test never depends on D-Bus/Credential Manager being reachable.
    /// </summary>
    private static (ServiceCollection Services, ServiceProvider Provider) ComposeLikeDesktop(string workspacePath)
    {
        var services = new ServiceCollection();
        services.AddKapibaraStudioInfrastructure(workspacePath);
        services.AddKapibaraStudioLocalAiInfrastructure();
        services.AddSingleton<ISecretStore>(new InMemoryProfileSecretStore());
        services.AddKapibaraStudioOpenAiAgentProvider();
        services.AddKapibaraStudioClaudeAgentProvider();
        services.AddSingleton<IAgentProviderCatalog>(
            provider => new DesktopAgentProviderCatalog(provider.GetRequiredService<AgentProviderCatalog>()));
        services.AddSingleton<WorkspaceService>();
        services.AddSingleton<WorkspaceViewModel>();
        return (services, services.BuildServiceProvider());
    }

    [Test]
    public async Task ClosingOneTabReleasesOnlyItsRequestsAndKeepsTheSharedWorkspaceAlive()
    {
        using var workspace = new ConnectionCredentialRecoveryTestWorkspace();
        var (_, provider) = ComposeLikeDesktop(workspace.Path);
        CancellationToken remainingLifetime;
        await using (provider)
        {
            var service = provider.GetRequiredService<WorkspaceService>();
            var vm = provider.GetRequiredService<WorkspaceViewModel>();
            vm.NewTabCommand.Execute(null);
            var a = vm.ActiveTab!;
            vm.NewTabCommand.Execute(null);
            var b = vm.ActiveTab!;
            Assert.Multiple(() =>
            {
                Assert.That(provider.GetServices<WorkspaceService>().Single(), Is.SameAs(service));
                Assert.That(vm.Workspace, Is.SameAs(service));
                Assert.That(provider.GetRequiredService<WorkspaceViewModel>(), Is.SameAs(vm));
                Assert.That(vm.Tabs, Is.EqualTo(new[] { a, b }));
                Assert.That(a.Operations, Is.SameAs(service.Operations));
                Assert.That(b.Operations, Is.SameAs(service.Operations));
                Assert.That(a.TraditionalCompletion, Is.SameAs(vm.TraditionalCompletion));
                Assert.That(b.TraditionalCompletion, Is.SameAs(vm.TraditionalCompletion));
                Assert.That(a.Autocomplete, Is.SameAs(b.Autocomplete));
            });

            const string text = "db.";
            var contextA = a.CaptureAiContextSnapshot(text, text.Length);
            var contextB = b.CaptureAiContextSnapshot(text, text.Length);
            remainingLifetime = contextB.PrefixCacheSessionLifetime;
            Assert.That(contextA.PrefixCacheSessionKey, Is.Not.EqualTo(contextB.PrefixCacheSessionKey));
            a.IsTreeResultView = true;
            Assert.That(vm.ResultView, Is.EqualTo(ResultViewMode.Tree));

            // Delay only the provider responses. Both tabs retain their real request ownership and cancellation.
            var delayedA = new DelayedTraditionalProvider();
            var delayedB = new DelayedTraditionalProvider();
            a.TraditionalCompletion = delayedA;
            b.TraditionalCompletion = delayedB;
            var deadline = TimeSpan.FromSeconds(5);
            var pendingA = a.GetTraditionalCompletionsAsync(text, text.Length, CancellationToken.None);
            var pendingB = b.GetTraditionalCompletionsAsync(text, text.Length, CancellationToken.None);
            try
            {
                await Task.WhenAll(delayedA.Entered, delayedB.Entered).WaitAsync(deadline);
                var cancelledA = 0;
                var cancelledB = 0;
                using var registrationA = delayedA.RequestToken.Register(() => Interlocked.Increment(ref cancelledA));
                using var registrationB = delayedB.RequestToken.Register(() => Interlocked.Increment(ref cancelledB));
                Assert.That((cancelledA, cancelledB), Is.EqualTo((0, 0)));
                Assert.That(contextA.PrefixCacheSessionLifetime.IsCancellationRequested, Is.False);
                vm.RemoveTab(a);
                a.IsJsonResultView = true;
                Assert.Multiple(() =>
                {
                    Assert.That(vm.Tabs.Single(), Is.SameAs(b));
                    Assert.That(vm.ActiveTab, Is.SameAs(b));
                    Assert.That(vm.ResultView, Is.EqualTo(ResultViewMode.Tree));
                    Assert.That(cancelledA, Is.EqualTo(1));
                    Assert.That(cancelledB, Is.Zero);
                    Assert.That(contextA.PrefixCacheSessionLifetime.IsCancellationRequested, Is.True);
                    Assert.That(remainingLifetime.IsCancellationRequested, Is.False);
                });
                b.IsJsonResultView = true;
                Assert.That(vm.ResultView, Is.EqualTo(ResultViewMode.Json));
                delayedB.Complete();
                var result = await pendingB.WaitAsync(deadline);
                Assert.That(result.Items.Single().Label, Is.EqualTo("changed"));
                Assert.That(provider.GetRequiredService<WorkspaceService>(), Is.SameAs(service));
                Assert.That(b.CaptureAiContextSnapshot(text, text.Length).PrefixCacheSessionKey,
                    Is.EqualTo(contextB.PrefixCacheSessionKey));
            }
            finally
            {
                delayedA.Complete();
                delayedB.Complete();
                try { await Task.WhenAll(pendingA, pendingB).WaitAsync(deadline); }
                catch (OperationCanceledException) when (pendingA.IsCanceled && pendingB.IsCompletedSuccessfully) { }
            }
            Assert.That(pendingA.IsCanceled, Is.True);
        }
        Assert.That(remainingLifetime.IsCancellationRequested, Is.True);
    }

    [Test]
    public void TheLocalAgentGetsTheMetadataToolsWithoutGrantingThemToOtherInProcessProviders()
    {
        using var workspace = new ConnectionCredentialRecoveryTestWorkspace();
        var (_, provider) = ComposeLikeDesktop(workspace.Path);
        using (provider)
        {
            var registry = provider.GetRequiredService<IAgentToolRegistry>();
            var local = registry.GetInProcessDescriptors(LocalAgentProvider.Id).Select(descriptor => descriptor.Name).ToArray();
            Assert.Multiple(() =>
            {
                // Without a stage of its own the local agent had no tool and every turn ended in LocalToolsUnavailable.
                Assert.That(local, Is.SupersetOf(DefaultMetadataTools));
                Assert.That(local, Does.Not.Contain(AgentToolRegistry.InsertOneToolName));
                Assert.That(registry.GetDescriptors(), Is.Empty, "OpenAI/Claude in-process continuam sem grant implícito.");
                Assert.That(registry.GetInProcessDescriptors(OpenAiAgentProvider.Id), Is.Empty);
            });
        }
    }

    [Test]
    public async Task StartupWithoutVaultNetworkLocalModelOrMcpResolvesEveryMainServiceAndProvidersReportSafeUnavailability()
    {
        using var workspace = new ConnectionCredentialRecoveryTestWorkspace();
        var (services, provider) = ComposeLikeDesktop(workspace.Path);

        // AC-15/DEG-01: the IDE's own services resolve without touching a provider, credential or MCP.
        Assert.DoesNotThrow(() => provider.GetRequiredService<WorkspaceViewModel>());
        Assert.DoesNotThrow(() => provider.GetRequiredService<WorkspaceService>());

        var registry = provider.GetRequiredService<IAgentToolRegistry>();
        var appCatalog = provider.GetRequiredService<AgentProviderCatalog>();
        var desktopCatalog = provider.GetRequiredService<IAgentProviderCatalog>();

        Assert.Multiple(() =>
        {
            Assert.That(services.Any(descriptor => descriptor.ServiceType == typeof(AgentBrokerHost)), Is.False,
                "O broker MCP continua opt-in; compor os providers externos não liga o ingresso MCP.");
            // ADR-056: the default stage is Metadata; still no document, write or per-session tool for in-process
            // providers, and every call needs a persisted grant.
            Assert.That(((AgentToolRegistry)registry).ExposureStage, Is.EqualTo(AgentToolExposureStage.Metadata));
            Assert.That(registry.GetDescriptors(), Is.Empty, "OpenAI/Claude in-process não recebem grant implícito.");
            Assert.That(registry.GetChannelDescriptors().Select(descriptor => descriptor.Name), Is.SupersetOf(
                DefaultMetadataTools), "As tools de metadados liberadas seguem disponíveis nos canais autenticados.");
            Assert.That(registry.FindDescriptor(AgentToolRegistry.InsertOneToolName), Is.Null, "write:null.");
            Assert.That(appCatalog.List().Select(entry => entry.Descriptor.ProviderId), Is.EquivalentTo(
                new[] { LocalAgentProvider.Id, OpenAiAgentProvider.Id, ClaudeAgentProvider.Id }));
            Assert.That(desktopCatalog, Is.InstanceOf<DesktopAgentProviderCatalog>());
        });

        // Listing before any explicit refresh must not have touched the vault or the network (AgentChatServicesFactory.cs'
        // IAgentProviderCatalog contract): everything starts as "not yet checked", already a safe/closed status.
        var beforeRefresh = desktopCatalog.List();
        Assert.Multiple(() =>
        {
            Assert.That(beforeRefresh, Has.Count.EqualTo(3));
            Assert.That(beforeRefresh, Has.All.Matches<AgentProviderPresentation>(entry => entry.IsAvailable == false));
        });

        await ((DesktopAgentProviderCatalog)desktopCatalog).RefreshAsync(CancellationToken.None);
        var afterRefresh = desktopCatalog.List();
        var openAi = afterRefresh.Single(entry => entry.ProviderId == OpenAiAgentProvider.Id);
        var claude = afterRefresh.Single(entry => entry.ProviderId == ClaudeAgentProvider.Id);
        var local = afterRefresh.Single(entry => entry.ProviderId == LocalAgentProvider.Id);

        Assert.Multiple(() =>
        {
            // Safe, ASCII, non-secret codes (Core/Agents/AgentProviderStatus.UnavailableCode contract) — never a
            // provider message, stack trace or vault path.
            Assert.That(openAi.IsAvailable, Is.False);
            Assert.That(openAi.Destination, Is.EqualTo(AgentDataDestinationKind.External));
            Assert.That(openAi.UnavailableReason, Is.EqualTo("CredentialNotConfigured"));
            Assert.That(claude.IsAvailable, Is.False);
            Assert.That(claude.Destination, Is.EqualTo(AgentDataDestinationKind.External));
            Assert.That(claude.UnavailableReason, Is.EqualTo("NotConfigured"));
            // The local provider is unaffected by the external ones and keeps reporting its own destination.
            Assert.That(local.Destination, Is.EqualTo(AgentDataDestinationKind.Local));
        });

        // AC-15: the desktop disposes the container synchronously at Exit; the external adapters (one of them,
        // ClaudeAgentProvider, owns an HttpMessageHandler) must not turn that into a throw.
        Assert.DoesNotThrow(provider.Dispose);
    }

    [Test]
    public async Task RegisteringAnAdditionalTestProviderMakesItAppearThroughTheSameCatalogWithoutBrandSpecificCode()
    {
        // AC-09: DesktopAgentProviderCatalog only reads AgentProviderCatalog entries/status — a provider it has never
        // heard of before is presented the same way as OpenAI/Claude/Local, with no code change to this catalog.
        using var workspace = new ConnectionCredentialRecoveryTestWorkspace();
        var services = new ServiceCollection();
        services.AddKapibaraStudioInfrastructure(workspace.Path);
        services.AddKapibaraStudioLocalAiInfrastructure();
        services.AddSingleton<ISecretStore>(new InMemoryProfileSecretStore());
        services.AddKapibaraStudioOpenAiAgentProvider();
        services.AddKapibaraStudioClaudeAgentProvider();
        services.AddSingleton<IAgentProvider>(new FixtureExternalProvider());
        services.AddSingleton<IAgentProviderCatalog>(
            provider => new DesktopAgentProviderCatalog(provider.GetRequiredService<AgentProviderCatalog>()));
        await using var provider = services.BuildServiceProvider();

        var catalog = (DesktopAgentProviderCatalog)provider.GetRequiredService<IAgentProviderCatalog>();
        await catalog.RefreshAsync(CancellationToken.None);
        var listed = catalog.List();
        var fixture = listed.SingleOrDefault(entry => entry.ProviderId == FixtureExternalProvider.Id);

        Assert.Multiple(() =>
        {
            Assert.That(listed, Has.Count.EqualTo(4), "Local + OpenAI + Claude + o novo provider de teste.");
            Assert.That(fixture, Is.Not.Null);
            Assert.That(fixture!.IsAvailable, Is.True);
            Assert.That(fixture.Destination, Is.EqualTo(AgentDataDestinationKind.External));
            Assert.That(fixture.SupportsStreaming, Is.True);
        });
    }
}
