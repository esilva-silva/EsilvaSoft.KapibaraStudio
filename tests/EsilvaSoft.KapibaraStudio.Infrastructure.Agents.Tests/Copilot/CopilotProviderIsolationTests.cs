using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Infrastructure.Agents;
using EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Copilot;
using EsilvaSoft.KapibaraStudio.SystemAdapters.Copilot;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;

namespace EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Tests.Copilot;

[TestFixture, Category("Unit")]
internal sealed class CopilotProviderIsolationTests
{
    private static readonly string[] ExpectedFilteredModels = ["model-a", "model-z"];

    [TestCase(true, AgentCapabilityEvidence.Homologated)]
    [TestCase(false, AgentCapabilityEvidence.AutomatedContract)]
    public async Task ExplicitAccountCheckDoesNotTransferWindowsEvidenceToLinux(bool isWindows, AgentCapabilityEvidence evidence)
    {
        var resources = new CopilotIsolationRuntimeResources();
        using var provider = new CopilotSubscriptionAgentProvider(new CopilotIsolationEmptyToolRegistry(), resources, new CopilotIsolationAccountCommands(),
            new CopilotIsolationHostPlatform(isWindows, !isWindows));
        Assert.That(provider.Describe().Capabilities.Evidence, Is.EqualTo(evidence));
        Assert.That(resources.AccountCalls, Is.Zero);
        await provider.CheckAccountAndModelsAsync();
        var status = await provider.GetStatusAsync(CancellationToken.None);
        Assert.That(status.IsAvailable, Is.True);
        Assert.That(status.Capabilities.Evidence, Is.EqualTo(evidence));
    }

    [Test]
    public async Task PassiveCatalogDoesNotProbeCliOrCreateSdkClient()
    {
        var resources = new CopilotIsolationRuntimeResources(); var commands = new CopilotIsolationAccountCommands();
        using var provider = new CopilotSubscriptionAgentProvider(new CopilotIsolationEmptyToolRegistry(), resources, commands);
        Assert.That(await provider.GetStatusAsync(CancellationToken.None), Is.SameAs(AgentProviderStatus.NotReported));
        Assert.That(commands.Probes, Is.Zero);
        Assert.That(resources.AccountCalls, Is.Zero);
        Assert.That(resources.SessionCalls, Is.Zero);
    }

    [Test]
    public async Task MissingCliPreventsAllClientCreation()
    {
        var resources = new CopilotIsolationRuntimeResources(); var commands = new CopilotIsolationAccountCommands { Installed = false };
        using var provider = new CopilotSubscriptionAgentProvider(new CopilotIsolationEmptyToolRegistry(), resources, commands);
        Assert.That((await provider.CheckAccountAndModelsAsync()).State, Is.EqualTo(CopilotAccountState.CliNotInstalled));
        Assert.That(resources.AccountCalls, Is.Zero);
    }

    [TestCase(CopilotCliAvailability.NotFound, "CopilotCliNotInstalled")]
    [TestCase(CopilotCliAvailability.InvalidPath, "CopilotCliPathInvalid")]
    [TestCase(CopilotCliAvailability.UnsupportedExecutable, "CopilotCliUnsupportedExecutable")]
    [TestCase(CopilotCliAvailability.NotExecutable, "CopilotCliNotExecutable")]
    [TestCase(CopilotCliAvailability.ProbeFailed, "CopilotCliProbeFailed")]
    [TestCase((CopilotCliAvailability)999, "CopilotCliProbeFailed")]
    public async Task CliDiagnosticIsPreservedAndBlocksAccountAndSessionClients(CopilotCliAvailability diagnostic, string code)
    {
        var resources = new CopilotIsolationRuntimeResources();
        var commands = new CopilotIsolationAccountCommands { Diagnostic = diagnostic };
        using var provider = new CopilotSubscriptionAgentProvider(new CopilotIsolationEmptyToolRegistry(), resources, commands);
        var account = await provider.CheckAccountAndModelsAsync();
        var status = await provider.GetStatusAsync(CancellationToken.None);
        Assert.Multiple(() =>
        {
            Assert.That(account.CliAvailability, Is.EqualTo(diagnostic));
            Assert.That(status.UnavailableCode, Is.EqualTo(code));
            Assert.That(status.IsAvailable || status.Capabilities.Chat, Is.False);
            Assert.That(status.Models, Is.Empty);
            Assert.That(resources.AccountCalls, Is.Zero);
            Assert.That(resources.SessionCalls, Is.Zero);
        });
        Assert.ThrowsAsync<InvalidOperationException>(async () => await provider.CreateSessionAsync(
            new(provider.ProviderId, "synthetic-model"), CancellationToken.None));
        Assert.That(resources.SessionCalls, Is.Zero);
    }

    [TestCase(false, "user", CopilotAccountState.NotLoggedIn)]
    [TestCase(true, "token", CopilotAccountState.OtherAuthentication)]
    public async Task AccountCheckUsesInjectedClientAndNeverCreatesSession(bool authenticated, string type, CopilotAccountState expected)
    {
        var resources = new CopilotIsolationRuntimeResources();
        resources.Account.Authentication = new(authenticated, type);
        using var provider = new CopilotSubscriptionAgentProvider(new CopilotIsolationEmptyToolRegistry(), resources, new CopilotIsolationAccountCommands());
        Assert.That((await provider.CheckAccountAndModelsAsync()).State, Is.EqualTo(expected));
        Assert.That(resources.Account.Disposals, Is.EqualTo(1));
        Assert.That(resources.SessionCalls, Is.Zero);
        Assert.That((await provider.GetStatusAsync(CancellationToken.None)).IsAvailable, Is.False);
    }

    [Test]
    public async Task ExplicitModelRefreshFiltersUnsafeIdsDeduplicatesSortsAndSelectsStableDefault()
    {
        var resources = new CopilotIsolationRuntimeResources();
        resources.Account.Models = ["model-z", "model-a", "model-z", "unsafe model", "bad\nmodel", new string('x', 129)];
        using var provider = new CopilotSubscriptionAgentProvider(new CopilotIsolationEmptyToolRegistry(), resources, new CopilotIsolationAccountCommands(), new CopilotIsolationHostPlatform(false, true));

        Assert.That((await provider.CheckAccountAndModelsAsync()).State, Is.EqualTo(CopilotAccountState.Subscription));
        var status = await provider.GetStatusAsync(CancellationToken.None);
        Assert.That(status.Models, Is.EqualTo(ExpectedFilteredModels));
        Assert.That(status.DefaultModel, Is.EqualTo("model-a"));
        Assert.That(status.Capabilities.Evidence, Is.EqualTo(AgentCapabilityEvidence.AutomatedContract));
    }

    [Test]
    public async Task RefreshAfterSubscriptionExpiresClearsModelsAndRejectsNewSessions()
    {
        var resources = new CopilotIsolationRuntimeResources();
        using var provider = new CopilotSubscriptionAgentProvider(new CopilotIsolationEmptyToolRegistry(), resources, new CopilotIsolationAccountCommands());
        await provider.CheckAccountAndModelsAsync();
        Assert.That((await provider.GetStatusAsync(CancellationToken.None)).IsAvailable, Is.True);

        resources.Account.Authentication = new(false, "user");
        Assert.That((await provider.CheckAccountAndModelsAsync()).State, Is.EqualTo(CopilotAccountState.NotLoggedIn));
        var expired = await provider.GetStatusAsync(CancellationToken.None);
        Assert.That(expired.IsAvailable, Is.False);
        Assert.That(expired.Models, Is.Empty);
        Assert.ThrowsAsync<InvalidOperationException>(async () => await provider.CreateSessionAsync(
            new AgentSessionOptions(provider.ProviderId, "synthetic-model"), CancellationToken.None));
        Assert.That(resources.SessionCalls, Is.Zero);
    }

    [TestCase("start")]
    [TestCase("authentication")]
    [TestCase("catalog")]
    [TestCase("protocol")]
    public async Task FailedAccountRefreshClearsAvailabilityAndRetryRecovers(string failurePoint)
    {
        var resources = new CopilotIsolationRuntimeResources();
        using var provider = new CopilotSubscriptionAgentProvider(new CopilotIsolationEmptyToolRegistry(), resources, new CopilotIsolationAccountCommands());
        await provider.CheckAccountAndModelsAsync();
        switch (failurePoint)
        {
            case "start": resources.Account.StartFailure = new IOException("synthetic start failure"); break;
            case "authentication": resources.Account.AuthenticationFailure = new IOException("synthetic auth failure"); break;
            case "catalog": resources.Account.ModelCatalogFailure = new IOException("synthetic catalog failure"); break;
            case "protocol": resources.Account.StartFailure = new InvalidOperationException("SDK protocol version mismatch"); break;
            default: throw new ArgumentOutOfRangeException(nameof(failurePoint));
        }

        Assert.That((await provider.CheckAccountAndModelsAsync()).State, Is.EqualTo(CopilotAccountState.Unavailable));
        var unavailable = await provider.GetStatusAsync(CancellationToken.None);
        Assert.That(unavailable.IsAvailable, Is.False);
        Assert.That(unavailable.UnavailableCode, Is.EqualTo(failurePoint == "protocol"
            ? "CopilotCliProtocolIncompatible" : "CopilotProviderUnavailable"));
        Assert.ThrowsAsync<InvalidOperationException>(async () => await provider.CreateSessionAsync(
            new AgentSessionOptions(provider.ProviderId, "synthetic-model"), CancellationToken.None));
        Assert.That(resources.SessionCalls, Is.Zero);

        resources.Account.StartFailure = null;
        resources.Account.AuthenticationFailure = null;
        resources.Account.ModelCatalogFailure = null;
        Assert.That((await provider.CheckAccountAndModelsAsync()).State, Is.EqualTo(CopilotAccountState.Subscription));
        Assert.That((await provider.GetStatusAsync(CancellationToken.None)).IsAvailable, Is.True);
    }

    [Test]
    public async Task EmptyEligibleModelCatalogDoesNotPublishAvailability()
    {
        var resources = new CopilotIsolationRuntimeResources();
        resources.Account.Models = ["unsafe model", "bad\tmodel"];
        using var provider = new CopilotSubscriptionAgentProvider(new CopilotIsolationEmptyToolRegistry(), resources, new CopilotIsolationAccountCommands());

        Assert.That((await provider.CheckAccountAndModelsAsync()).State, Is.EqualTo(CopilotAccountState.Subscription));
        var status = await provider.GetStatusAsync(CancellationToken.None);
        Assert.That(status.IsAvailable, Is.False);
        Assert.That(status.UnavailableCode, Is.EqualTo("CopilotNoModels"));
        Assert.That(status.Models, Is.Empty);
    }

    [Test]
    public async Task AccountModelAndReservationGuardsPrecedeSessionClientCreation()
    {
        var resources = new CopilotIsolationRuntimeResources();
        using var provider = new CopilotSubscriptionAgentProvider(new CopilotIsolationEmptyToolRegistry(), resources, new CopilotIsolationAccountCommands());
        var options = new AgentSessionOptions(provider.ProviderId, "synthetic-model");
        Assert.ThrowsAsync<InvalidOperationException>(async () => await provider.CreateSessionAsync(options, CancellationToken.None));
        await provider.CheckAccountAndModelsAsync();
        Assert.ThrowsAsync<InvalidOperationException>(async () => await provider.CreateSessionAsync(options, CancellationToken.None));
        Assert.That(resources.SessionCalls, Is.Zero);
        await using var session = await provider.CreateSessionAsync(options with
        {
            PersistProviderSession = false, WorkingDirectory = "synthetic-captured-directory"
        }, CancellationToken.None);
        Assert.That(resources.SessionCalls, Is.EqualTo(1));
        Assert.That(resources.LastPersistent, Is.False);
        Assert.That(resources.LastWorkingDirectory, Is.EqualTo("synthetic-captured-directory"));
        Assert.That(resources.Session.Starts, Is.Zero, "Creating a host session alone must not start a runtime.");
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("removed-model")]
    [TestCase("unsafe model")]
    public async Task IneligibleModelCannotCreateAClientOrFallbackToTheCatalogDefault(string? model)
    {
        var resources = new CopilotIsolationRuntimeResources();
        using var provider = new CopilotSubscriptionAgentProvider(new CopilotIsolationEmptyToolRegistry(), resources, new CopilotIsolationAccountCommands());
        await provider.CheckAccountAndModelsAsync();
        Assert.That((await provider.GetStatusAsync(CancellationToken.None)).DefaultModel, Is.Not.Null);
        Assert.ThrowsAsync<InvalidOperationException>(async () => await provider.CreateSessionAsync(
            new AgentSessionOptions(provider.ProviderId, model) { PersistProviderSession = false }, CancellationToken.None));
        Assert.That(resources.SessionCalls, Is.Zero);
        Assert.That(resources.Session.Starts, Is.Zero);
    }

    [Test]
    public async Task CatalogRemovalBlocksTheOldModelBeforeCreatingAnotherSessionClient()
    {
        var resources = new CopilotIsolationRuntimeResources();
        using var provider = new CopilotSubscriptionAgentProvider(new CopilotIsolationEmptyToolRegistry(), resources, new CopilotIsolationAccountCommands());
        await provider.CheckAccountAndModelsAsync();
        resources.Account.Models = ["replacement-model"];
        await provider.CheckAccountAndModelsAsync();
        Assert.ThrowsAsync<InvalidOperationException>(async () => await provider.CreateSessionAsync(
            new AgentSessionOptions(provider.ProviderId, "synthetic-model") { PersistProviderSession = false }, CancellationToken.None));
        Assert.That(resources.SessionCalls, Is.Zero);
        Assert.That(resources.Session.Starts, Is.Zero);
    }

    [Test]
    public async Task LogoutRequiresConfirmationBeforeCallingCommands()
    {
        var resources = new CopilotIsolationRuntimeResources(); var commands = new CopilotIsolationAccountCommands();
        using var provider = new CopilotSubscriptionAgentProvider(new CopilotIsolationEmptyToolRegistry(), resources, commands);
        Assert.ThrowsAsync<InvalidOperationException>(async () => await provider.LogoutAsync(false));
        Assert.That(commands.Actions, Is.Empty);
        Assert.That(resources.AccountCalls, Is.Zero);
    }

    [TestCase(CopilotAccountCommandState.CommandFailed, 0)]
    [TestCase(CopilotAccountCommandState.Completed, 1)]
    public async Task LoginRefreshesAccountOnlyAfterCommandCompletes(CopilotAccountCommandState state, int refreshes)
    {
        var resources = new CopilotIsolationRuntimeResources(); var commands = new CopilotIsolationAccountCommands { Result = state };
        using var provider = new CopilotSubscriptionAgentProvider(new CopilotIsolationEmptyToolRegistry(), resources, commands);
        Assert.That((await provider.LoginAsync()).State, Is.EqualTo(state));
        Assert.That(commands.Actions.Single(), Is.EqualTo("login"));
        Assert.That(resources.AccountCalls, Is.EqualTo(refreshes));
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task NativeCleanupFailureKeepsLocalStateAndCanRetry(bool volatileSession)
    {
        var resources = new CopilotIsolationRuntimeResources();
        var store = volatileSession ? resources.Volatile : resources.Persistent;
        store.ReserveSession("synthetic-id");
        resources.Cleanup.SessionExists = true;
        resources.Cleanup.DeleteFailure = new IOException("synthetic deletion failure");
        using var provider = new CopilotSubscriptionAgentProvider(new CopilotIsolationEmptyToolRegistry(), resources, new CopilotIsolationAccountCommands());
        Assert.ThrowsAsync<IOException>(async () => await provider.DeleteProviderSessionAsync("synthetic-id", CancellationToken.None));
        Assert.That(store.ContainsSession("synthetic-id"), Is.True);
        resources.Cleanup.DeleteFailure = null;
        await provider.DeleteProviderSessionAsync("synthetic-id", CancellationToken.None);
        Assert.That(store.ContainsSession("synthetic-id"), Is.False);
        Assert.That(resources.CleanupCalls, Is.EqualTo(2));
        Assert.That(resources.AccountCalls, Is.Zero);
    }

    [Test]
    public void CompositionPreservesInjectedPortsAndProviderOwnsResourcesOnce()
    {
        var resources = new CopilotIsolationRuntimeResources(); var commands = new CopilotIsolationAccountCommands(); var factory = new CopilotIsolationResourceFactory(resources);
        var services = new ServiceCollection();
        services.AddSingleton<IAgentToolRegistry>(new CopilotIsolationEmptyToolRegistry());
        services.AddSingleton<ICopilotAccountCommands>(commands);
        services.AddSingleton<ICopilotRuntimeResourcesFactory>(factory);
        services.AddKapibaraStudioCopilotSubscriptionAgentProvider();
        using var container = services.BuildServiceProvider();
        var provider = container.GetRequiredService<CopilotSubscriptionAgentProvider>();
        Assert.That(container.GetRequiredService<IAgentProvider>(), Is.SameAs(provider));
        Assert.That(factory.Creations, Is.EqualTo(1));
        Assert.That(resources.AccountCalls, Is.Zero);
        provider.Dispose(); provider.Dispose();
        Assert.That(resources.Disposals, Is.EqualTo(1));
    }
}
