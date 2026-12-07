using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Desktop;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;
using EsilvaSoft.KapibaraStudio.Infrastructure;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

[TestFixture]
public sealed class WorkspaceBehaviorTests
{
    [Test]
    public async Task DebouncePersistsLatestDraftAndOnlyOptedInInput()
    {
        using var context = new WorkspaceTestContext();
        var clock = new ManualTimeProvider();
        using var vm = new WorkspaceViewModel(context.Workspace, context.Repository, timeProvider: clock);
        await vm.InitializeAsync();
        var saved = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        vm.PropertyChanged += (_, e) => { if (e.PropertyName == nameof(vm.SessionStatus)) saved.TrySetResult(); };
        var writesBefore = context.Repository.SessionWriteAttempts;
        vm.ActiveTab!.Text = "first";
        clock.Advance(TimeSpan.FromMilliseconds(500));
        vm.ActiveTab.Text = "latest";
        vm.ActiveTab.InputJson = "{\"parameter\":42}"; vm.ActiveTab.PersistInput = true;
        clock.Advance(TimeSpan.FromMilliseconds(749));
        Assert.That(context.Repository.SessionWriteAttempts, Is.EqualTo(writesBefore), "A última edição reinicia o debounce.");
        clock.Advance(TimeSpan.FromMilliseconds(1));
        await saved.Task.WaitAsync(TimeSpan.FromSeconds(5));
        var session = await context.Repository.LoadSessionAsync();
        Assert.That(context.Repository.SessionWriteAttempts, Is.EqualTo(writesBefore + 1));
        Assert.That(session.Tabs.Single().Text, Is.EqualTo("latest"));
        Assert.That(session.Tabs.Single().InputJson, Is.EqualTo("{\"parameter\":42}"));
    }
    [Test]
    public async Task DebouncedSaveFailureIsVisibleAndTheDraftCanBeRetried()
    {
        using var context = new WorkspaceTestContext();
        var clock = new ManualTimeProvider();
        var repository = new FailingSessionRepository();
        using var vm = new WorkspaceViewModel(context.Workspace, repository, timeProvider: clock);
        await vm.InitializeAsync();
        var failed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        vm.PropertyChanged += (_, e) => { if (e.PropertyName == nameof(vm.SessionStatus) && vm.SessionStatus.Contains("não salvo", StringComparison.Ordinal)) failed.TrySetResult(); };
        vm.ActiveTab!.Text = "keep this draft";

        clock.Advance(TimeSpan.FromMilliseconds(750));
        await failed.Task.WaitAsync(TimeSpan.FromSeconds(5));

        Assert.That(repository.SaveAttempts, Is.EqualTo(1));
        Assert.That(vm.ActiveTab.Text, Is.EqualTo("keep this draft"));
        repository.FailSave = false;
        await vm.SaveSessionAsync();
        Assert.That(repository.SaveAttempts, Is.EqualTo(2));
        Assert.That(vm.SessionStatus, Does.Contain("atualizados"));
    }

    [Test]
    public async Task DisposingWorkspaceCancelsPendingDebouncedSave()
    {
        using var context = new WorkspaceTestContext();
        var clock = new ManualTimeProvider();
        using var vm = new WorkspaceViewModel(context.Workspace, context.Repository, timeProvider: clock);
        await vm.InitializeAsync();
        var writesBefore = context.Repository.SessionWriteAttempts;
        vm.ActiveTab!.Text = "pending draft";

        vm.Dispose();
        clock.Advance(TimeSpan.FromSeconds(1));

        Assert.That(context.Repository.SessionWriteAttempts, Is.EqualTo(writesBefore));
    }

    [Test]
    public async Task FailedSaveIsVisibleKeepsDraftAndCanBeRetried()
    {
        using var context = new WorkspaceTestContext();
        var repository = new FailingSessionRepository();
        using var vm = new WorkspaceViewModel(context.Workspace, repository);
        await vm.InitializeAsync(); vm.ActiveTab!.Text = "keep this draft";
        Assert.ThrowsAsync<IOException>(() => vm.SaveSessionAsync());
        Assert.That(vm.SessionStatus, Does.Contain("não salvo"));
        Assert.That(vm.ActiveTab.Text, Is.EqualTo("keep this draft"));
        repository.FailSave = false; await vm.SaveSessionAsync();
        Assert.That(vm.SessionStatus, Does.Contain("atualizados"));
    }

    [Test]
    public async Task UnreadableSessionIsNeverOverwrittenByAutomaticDefaults()
    {
        using var context = new WorkspaceTestContext();
        var repository = new FailingSessionRepository { FailLoad = true };
        using var vm = new WorkspaceViewModel(context.Workspace, repository);
        await vm.InitializeAsync(); vm.ActiveTab!.Text = "new content";
        Assert.ThrowsAsync<InvalidOperationException>(() => vm.SaveSessionAsync());
        Assert.That(repository.SaveAttempts, Is.Zero);
        Assert.That(vm.SessionStatus, Does.Contain("recuperar"));
    }

    [Test]
    public async Task OpeningAfterConnectionTestKeepsTheExplorerAndTabConnected()
    {
        using var context = new WorkspaceTestContext();
        var profile = ConnectionProfile.Create("Local", "mongodb://localhost", "loja");
        await context.Repository.SaveAsync(profile);
        using var workspace = new WorkspaceViewModel(context.Workspace, context.Repository);
        await workspace.InitializeAsync();
        var connected = workspace.Profiles.Single().MarkConnected();
        await context.Repository.SaveAsync(connected);

        await workspace.OpenConnectionAsync(connected);
        var root = workspace.Roots.Single();
        await workspace.ReloadProfilesAsync();

        Assert.That(workspace.Roots.Single(), Is.SameAs(root));
        Assert.That(root.IsConnected, Is.True);
        Assert.That(workspace.SelectedNode, Is.SameAs(root));
        Assert.That(root.Children.Select(node => node.Name), Does.Contain("loja"));
        Assert.That(workspace.ActiveTab!.IsConnected, Is.True);
        Assert.That(workspace.ActiveTab.Profile!.LastConnectedAt, Is.Not.Null);
    }

    [Test]
    public async Task EditingProfileDisconnectsOldExplorerAndUpdatesReadOnlyPolicy()
    {
        using var context = new WorkspaceTestContext();
        var profile = ConnectionProfile.Create("Local", "mongodb://localhost");
        await context.Repository.SaveAsync(profile);
        using var vm = new WorkspaceViewModel(context.Workspace, context.Repository);
        await vm.InitializeAsync(); await vm.OpenConnectionAsync(profile); vm.BindActiveTab(profile, "loja", "clientes");
        await context.Repository.SaveAsync(profile with { ConnectionString = "mongodb://other-host", IsReadOnly = true });
        await vm.ReloadProfilesAsync();
        Assert.That(vm.Roots, Has.Count.EqualTo(1));
            Assert.That(vm.Roots[0].IsConnected, Is.False);
            Assert.That(vm.Roots[0].Children.All(n => n.Kind == ExplorerNodeKind.Placeholder), Is.True);
        Assert.That(vm.ActiveTab!.IsConnected, Is.False);
        Assert.That(vm.ActiveTab.Profile!.IsReadOnly, Is.True);
        Assert.That(vm.ActiveTab.Database, Is.EqualTo("loja"));
    }

    [Test]
    public async Task SessionRestoresOrderTextAndDestinationWithoutConnectingOrResults()
    {
        using var context = new WorkspaceTestContext();
        var profile = ConnectionProfile.Create("Local", "mongodb://localhost");
        await context.Repository.SaveAsync(profile);
        using (var vm = new WorkspaceViewModel(context.Workspace, context.Repository))
        {
            await vm.InitializeAsync(); await vm.OpenConnectionAsync(profile);
            vm.BindActiveTab(profile, "loja", "clientes");
            vm.ActiveTab!.Text = "const rascunho = 1;"; vm.ActiveTab.InputJson = "{\"sensitive\":1}";
            vm.NewTabCommand.Execute(null); vm.ActiveTab!.Text = "const segundo = 2;";
            await vm.SaveSessionAsync();
        }
        using var restored = new WorkspaceViewModel(context.Workspace, context.Repository);
        await restored.InitializeAsync();
        Assert.Multiple(() =>
        {
            Assert.That(restored.Tabs, Has.Count.EqualTo(2));
            Assert.That(restored.Tabs[0].Text, Is.EqualTo("const rascunho = 1;"));
            Assert.That(restored.Tabs[0].Database, Is.EqualTo("loja"));
            Assert.That(restored.Tabs[0].InputJson, Is.EqualTo("{}"));
            Assert.That(restored.ActiveTab, Is.SameAs(restored.Tabs[1]));
            Assert.That(restored.Roots, Has.Count.EqualTo(1));
            Assert.That(restored.Roots[0].IsConnected, Is.False);
            Assert.That(restored.Roots[0].Children.All(n => n.Kind == ExplorerNodeKind.Placeholder), Is.True);
            Assert.That(restored.Tabs.All(t => !t.IsConnected && t.Documents.Count == 0), Is.True);
        });
    }

    [Test]
    public async Task RemovingTabRemovesItsPersistedDraft()
    {
        using var context = new WorkspaceTestContext();
        using var vm = new WorkspaceViewModel(context.Workspace, context.Repository);
        await vm.InitializeAsync(); vm.ActiveTab!.Text = "discard me"; await vm.SaveSessionAsync();
        vm.RemoveTab(vm.ActiveTab); await vm.SaveSessionAsync();
        Assert.That((await context.Repository.LoadSessionAsync()).Tabs, Is.Empty);
    }

    [Test]
    public async Task OpeningSameCollectionCreatesIndependentDraftsAndSelectionDoesNotRetargetThem()
    {
        using var context = new WorkspaceTestContext();
        using var vm = new WorkspaceViewModel(context.Workspace, context.Repository);
        await vm.InitializeAsync();
        await vm.OpenConnectionAsync(ConnectionProfile.Create("Local", "mongodb://localhost"));
        var database = vm.Roots[0].Children[0]; await database.LoadAsync();
        var collection = database.Children[0];
        vm.OpenCollection(collection);
        var first = vm.ActiveTab!;
        first.Text = "// rascunho preservado";
        vm.OpenCollection(collection);
        var second = vm.ActiveTab!;
        Assert.That(second, Is.Not.SameAs(first));
        Assert.That(second.Text, Is.EqualTo("db.getCollection(\"clientes\").find({}).limit(100)"));
        vm.SelectedNode = vm.Roots[0].Children[1];
        Assert.That((second.Profile, second.Database, second.Collection), Is.EqualTo((collection.Profile, collection.Database, collection.Collection)));
        Assert.That(first.Text, Is.EqualTo("// rascunho preservado"));
        await vm.SaveSessionAsync();
        using var restored = new WorkspaceViewModel(context.Workspace, context.Repository);
        await restored.InitializeAsync();
        Assert.That(restored.Tabs.Any(tab => tab.Text == first.Text), Is.True);
        Assert.That(restored.Tabs.Any(tab => tab.Text == second.Text && tab.Collection == collection.Collection), Is.True);
    }

    [Test]
    public async Task ExplorerLoadsOnlyExpandedBankAndNeverExecutesQuery()
    {
        using var context = new WorkspaceTestContext();
        using var vm = new WorkspaceViewModel(context.Workspace, context.Repository);
        await vm.InitializeAsync(); await vm.OpenConnectionAsync(ConnectionProfile.Create("Local", "mongodb://localhost"));
        var bank = vm.Roots[0].Children[0]; await bank.LoadAsync();
        vm.OpenCollection(bank.Children[0]);
        Assert.That(vm.ActiveTab!.Mode, Is.EqualTo("Console"));
        Assert.That(vm.ActiveTab.Text, Does.Contain("db.getCollection("));
        Assert.That(vm.ActiveTab.Text, Is.EqualTo("db.getCollection(\"clientes\").find({}).limit(100)"));
        Assert.That(vm.Roots[0].Children[1].Children[0].Name, Is.EqualTo("Expandir para carregar"));
    }

}
