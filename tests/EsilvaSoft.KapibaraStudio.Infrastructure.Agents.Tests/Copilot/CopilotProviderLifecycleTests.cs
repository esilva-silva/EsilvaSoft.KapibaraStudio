using System.Collections.Concurrent;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Copilot;
using EsilvaSoft.KapibaraStudio.SystemAdapters.Copilot;
using GitHub.Copilot;
using NUnit.Framework;

namespace EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Tests.Copilot;

[TestFixture, Category("Unit")]
internal sealed class CopilotProviderLifecycleTests
{
    private static readonly TimeSpan Deadline = TimeSpan.FromSeconds(5);
    private static readonly string[] AccountCloseOrder = ["account-closed", "owner-closed"];
    private static readonly string[] CancelledAccountCloseOrder = ["account-closed"];
    private static readonly string[] CleanupCloseOrder = ["cleanup-closed", "owner-closed"];

    [TestCase(false, false, TestName = "CancelledAccountCatalogCannotPublishAvailableModels")]
    [TestCase(true, false, TestName = "CancelledAccountCatalogCannotPublishNoModels")]
    [TestCase(false, true, TestName = "CancelledAccountCatalogFailureCannotPublishUnavailable")]
    public async Task CancelledAccountCatalogPreservesSnapshotAndClosesClient(bool emptyCatalog, bool catalogFails)
    {
        var resources = new CopilotLifecycleRuntimeResources();
        resources.Account.WaitForCatalog = true;
        resources.Account.EmptyCatalog = emptyCatalog;
        resources.Account.CatalogFails = catalogFails;
        using var provider = new CopilotSubscriptionAgentProvider(new CopilotLifecycleEmptyToolRegistry(), resources, new CopilotLifecycleAccountCommands());
        var initialStatus = await provider.GetStatusAsync(CancellationToken.None);
        using var cancellation = new CancellationTokenSource();
        var check = provider.CheckAccountAndModelsAsync(cancellation.Token);
        await resources.Account.CatalogEntered.Task.WaitAsync(Deadline);
        cancellation.Cancel();
        resources.Account.ReleaseCatalog.TrySetResult();

        Assert.CatchAsync<OperationCanceledException>(async () => await check.WaitAsync(Deadline));
        Assert.That(await provider.GetStatusAsync(CancellationToken.None), Is.SameAs(initialStatus));
        Assert.That(resources.Operations, Is.EqualTo(CancelledAccountCloseOrder));
        Assert.Throws<InvalidOperationException>(() => provider.CreateSessionAsync(
            new AgentSessionOptions(provider.ProviderId, "synthetic-model") { PersistProviderSession = false },
            CancellationToken.None));
        Assert.That(resources.SessionCreations, Is.Zero);

        resources.Account.EmptyCatalog = false;
        resources.Account.CatalogFails = false;
        Assert.That((await provider.CheckAccountAndModelsAsync()).State, Is.EqualTo(CopilotAccountState.Subscription));
        Assert.That((await provider.GetStatusAsync(CancellationToken.None)).IsAvailable, Is.True);
        Assert.That(resources.AccountCreations, Is.EqualTo(2), "The cancelled check releases the gate for a fresh check.");
        Assert.That(resources.Operations.Count, Is.EqualTo(2), "Each check closes its account client.");
    }

    [Test]
    public async Task DisposeWaitsForPendingAccountClientAndRejectsQueuedRefresh()
    {
        var resources = new CopilotLifecycleRuntimeResources();
        resources.Account.WaitForCatalog = true;
        using var provider = new CopilotSubscriptionAgentProvider(new CopilotLifecycleEmptyToolRegistry(), resources, new CopilotLifecycleAccountCommands());
        var activeCheck = provider.CheckAccountAndModelsAsync();
        await resources.Account.CatalogEntered.Task.WaitAsync(Deadline);
        var queuedCheck = provider.CheckAccountAndModelsAsync();
        var disposal = Task.Factory.StartNew(provider.Dispose, CancellationToken.None,
            TaskCreationOptions.LongRunning, TaskScheduler.Default);
        try
        {
            Assert.That(SpinWait.SpinUntil(() => IsTerminal(provider), Deadline), Is.True);
            Assert.That(resources.Disposals, Is.Zero, "An open account client still owns the resources.");
            Assert.That(disposal.IsCompleted, Is.False);
            resources.Account.ReleaseCatalog.TrySetResult();

            Assert.ThrowsAsync<ObjectDisposedException>(async () => await activeCheck.WaitAsync(Deadline));
            Assert.ThrowsAsync<ObjectDisposedException>(async () => await queuedCheck.WaitAsync(Deadline));
            await disposal.WaitAsync(Deadline);
            Assert.That(resources.AccountCreations, Is.EqualTo(1), "The queued refresh must not start another probe.");
            Assert.That(resources.Operations, Is.EqualTo(AccountCloseOrder));
            Assert.That(IsTerminal(provider), Is.True, "A late catalog must not restore availability.");
        }
        finally
        {
            resources.Account.ReleaseCatalog.TrySetResult();
            await disposal.WaitAsync(Deadline);
        }
    }

    [Test]
    public async Task DisposeWaitsForPendingCleanupBeforeClosingStorage()
    {
        var resources = new CopilotLifecycleRuntimeResources();
        resources.Volatile.ReserveSession("owned-session");
        resources.Cleanup.WaitForDelete = true;
        using var provider = new CopilotSubscriptionAgentProvider(new CopilotLifecycleEmptyToolRegistry(), resources, new CopilotLifecycleAccountCommands());
        var cleanup = provider.DeleteProviderSessionAsync("owned-session", CancellationToken.None);
        await resources.Cleanup.DeleteEntered.Task.WaitAsync(Deadline);
        var queuedCheck = provider.CheckAccountAndModelsAsync();
        var disposal = Task.Factory.StartNew(provider.Dispose, CancellationToken.None,
            TaskCreationOptions.LongRunning, TaskScheduler.Default);
        try
        {
            Assert.That(SpinWait.SpinUntil(() => IsTerminal(provider), Deadline), Is.True);
            Assert.That(resources.Disposals, Is.Zero);
            Assert.That(resources.Volatile.ContainsSession("owned-session"), Is.True);
            resources.Cleanup.ReleaseDelete.TrySetResult();
            await cleanup.WaitAsync(Deadline);
            Assert.ThrowsAsync<ObjectDisposedException>(async () => await queuedCheck.WaitAsync(Deadline));
            await disposal.WaitAsync(Deadline);
            Assert.That(resources.Volatile.ContainsSession("owned-session"), Is.False);
            Assert.That(resources.AccountCreations, Is.Zero);
            Assert.That(resources.Operations, Is.EqualTo(CleanupCloseOrder));
        }
        finally
        {
            resources.Cleanup.ReleaseDelete.TrySetResult();
            await disposal.WaitAsync(Deadline);
        }
    }

    [Test]
    public async Task DisposedProviderRejectsAllResourceAndAccountOperations()
    {
        var resources = new CopilotLifecycleRuntimeResources();
        var commands = new CopilotLifecycleAccountCommands();
        using var provider = new CopilotSubscriptionAgentProvider(new CopilotLifecycleEmptyToolRegistry(), resources, commands);
        await provider.CheckAccountAndModelsAsync();
        provider.Dispose();
        provider.Dispose();

        Assert.Throws<ObjectDisposedException>(() => provider.GetStatusAsync(CancellationToken.None));
        Assert.Throws<ObjectDisposedException>(() => provider.CreateSessionAsync(
            new AgentSessionOptions(provider.ProviderId, "synthetic-model") { PersistProviderSession = false },
            CancellationToken.None));
        Assert.ThrowsAsync<ObjectDisposedException>(async () => await provider.CheckAccountAndModelsAsync());
        Assert.ThrowsAsync<ObjectDisposedException>(async () => await provider.LoginAsync());
        Assert.ThrowsAsync<ObjectDisposedException>(async () => await provider.LogoutAsync(true));
        Assert.ThrowsAsync<ObjectDisposedException>(async () => await provider.DeleteProviderSessionAsync(
            "synthetic-session", CancellationToken.None));
        Assert.That(resources.Disposals, Is.EqualTo(1));
        Assert.That(resources.AccountCreations, Is.EqualTo(1));
        Assert.That(resources.SessionCreations, Is.Zero);
        Assert.That(resources.CleanupCreations, Is.Zero);
        Assert.That(commands.Actions, Is.Zero);
    }

    private static bool IsTerminal(CopilotSubscriptionAgentProvider provider)
    {
        try { _ = provider.GetStatusAsync(CancellationToken.None); return false; }
        catch (ObjectDisposedException) { return true; }
    }
}
