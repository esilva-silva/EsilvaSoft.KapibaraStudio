using EsilvaSoft.KapibaraStudio.Application;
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
        await vm.Details.SelectionTask;
        var originalTab = vm.ActiveTab!;
        var originalDestination = (originalTab.Profile, originalTab.Database, originalTab.Collection);
        var calls = new System.Collections.Concurrent.ConcurrentQueue<(string Method, string? Collection)>();
        var firstStats = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        var originalHandler = context.Mongo.Handler!;
        context.Mongo.Handler = (method, arguments) =>
        {
            var collection = arguments.Length > 2 ? arguments[2] as string : null;
            calls.Enqueue((method, collection));
            return method switch
            {
                nameof(IMongoWorkspaceService.GetCollectionStatsAsync) when collection == "clientes" => firstStats.Task,
                nameof(IMongoWorkspaceService.GetCollectionStatsAsync) => Task.FromResult("selected-stats"),
                nameof(IMongoWorkspaceService.GetCollectionDefinitionAsync) => Task.FromResult("collection-definition"),
                _ => originalHandler(method, arguments)
            };
        };

        var bank = vm.Roots[0].Children[0];
        await bank.LoadAsync();
        var first = bank.Children.Single(node => node.Collection == "clientes");
        var second = bank.Children.Single(node => node.Collection == "pedidos");
        vm.SelectedNode = first;
        var lateSelection = vm.Details.SelectionTask;
        try
        {
            vm.SelectedNode = second;
            await vm.Details.SelectionTask.WaitAsync(TimeSpan.FromSeconds(5));
            Assert.That(vm.ActiveTab, Is.SameAs(originalTab));
            vm.OpenCollection(second);
        }
        finally
        {
            firstStats.TrySetResult("obsolete-stats");
            await lateSelection.WaitAsync(TimeSpan.FromSeconds(5));
        }

        Assert.That(vm.Details.Node, Is.SameAs(second));
        Assert.That(vm.Details.Text, Does.Contain("selected-stats").And.Contain("collection-definition").And.Not.Contain("obsolete-stats"));
        Assert.That(vm.ActiveTab!.Mode, Is.EqualTo("Console"));
        Assert.That(vm.ActiveTab.Text, Is.EqualTo("db.getCollection(\"pedidos\").find({}).limit(100)"));
        Assert.That(vm.Roots[0].Children[1].Children[0].Name, Is.EqualTo("Expandir para carregar"));
        Assert.That((originalTab.Profile, originalTab.Database, originalTab.Collection), Is.EqualTo(originalDestination));
        Assert.That(calls, Does.Contain((nameof(IMongoWorkspaceService.GetCollectionStatsAsync), "clientes")));
        Assert.That(calls, Does.Contain((nameof(IMongoWorkspaceService.GetCollectionStatsAsync), "pedidos")));
        Assert.That(calls, Does.Contain((nameof(IMongoWorkspaceService.GetCollectionDefinitionAsync), "pedidos")));
        Assert.That(calls.All(call => call.Method is nameof(IMongoWorkspaceService.GetCollectionNamesAsync)
            or nameof(IMongoWorkspaceService.GetCollectionStatsAsync) or nameof(IMongoWorkspaceService.GetCollectionDefinitionAsync)), Is.True);
    }

    [Test]
    public async Task QueryCapturesSelectionDestinationAndOptionsBeforeOperationChanged()
    {
        using var context = new WorkspaceTestContext();
        var original = ConnectionProfile.Create("Original", "mongodb://original.test") with
        {
            TargetHost = "primary.original.test:27017",
            SourceGenerationId = Guid.NewGuid()
        };
        var replacement = ConnectionProfile.Create("Replacement", "mongodb://replacement.test");
        const string selection = """{"_id":{"$numberLong":"9007199254740993"}}""";
        var expected = new MongoQuery("original_db", "original_collection", selection,
            ProjectionJson: """{"name":1}""", SortJson: """{"name":-1}""", Limit: 17, Skip: 5,
            HintJson: """{"name":-1}""", MaxTimeMs: 7010, Comment: "captured", BatchSize: 3,
            CollationJson: """{"locale":"simple"}""");
        using var tab = new WorkspaceTabViewModel(context.Workspace)
        {
            Profile = original,
            Database = expected.Database,
            Collection = expected.Collection,
            IsConnected = true,
            Mode = "Consulta JSON",
            Text = """{"fromEditor":true}""",
            Projection = expected.ProjectionJson!,
            Sort = expected.SortJson!,
            Limit = expected.Limit,
            Skip = expected.Skip,
            Hint = expected.HintJson!,
            MaxTimeMs = expected.MaxTimeMs!.Value,
            Comment = expected.Comment!,
            BatchSize = expected.BatchSize!.Value,
            Collation = expected.CollationJson!
        };
        var requests = new List<(string Method, ConnectionProfile Profile, MongoQuery Query)>();
        context.Mongo.Handler = (method, args) =>
        {
            requests.Add((method, (ConnectionProfile)args[0]!, (MongoQuery)args[1]!));
            return Task.FromResult(new QueryPage(["""{"name":"captured"}"""], TimeSpan.Zero, false));
        };

        var changed = 0;
        var operations = tab.Operations;
        void OnChanged(object? sender, EventArgs e)
        {
            operations.Changed -= OnChanged;
            changed++;
            tab.Profile = replacement;
            tab.Database = "different_db";
            tab.Collection = "different_collection";
            tab.Text = """{"changed":true}""";
            tab.Projection = "";
            tab.Sort = "";
            tab.Limit = 2;
            tab.Skip = 0;
            tab.Hint = "";
            tab.MaxTimeMs = 100;
            tab.Comment = "";
            tab.BatchSize = 1;
            tab.Collation = "";
            tab.HistoryEnabled = false;
        }
        operations.Changed += OnChanged;
        try
        {
            await tab.ExecuteCommand.ExecuteAsync(selection).WaitAsync(TimeSpan.FromSeconds(5));
        }
        finally
        {
            operations.Changed -= OnChanged;
        }

        var request = requests.Single();
        var origin = tab.ResultSets.Single().Origin;
        var history = (await context.Workspace.GetRecentQueryHistoryAsync(original.Id)).Single();
        Assert.Multiple(() =>
        {
            Assert.That(changed, Is.EqualTo(1));
            Assert.That(request.Method, Is.EqualTo(nameof(IMongoWorkspaceService.QueryAsync)));
            Assert.That(request.Profile, Is.SameAs(original));
            Assert.That(request.Query, Is.EqualTo(expected));
            Assert.That((origin.Profile, origin.Database, origin.Collection),
                Is.EqualTo((original, expected.Database, expected.Collection)));
            Assert.That(history.ToQuery(), Is.EqualTo(expected));
            Assert.That(tab.Profile, Is.SameAs(replacement));
            Assert.That(tab.Text, Is.EqualTo("""{"changed":true}"""));
        });
    }

    [Test]
    public async Task ReverseQueryCompletionKeepsEachResultAndHistoryWithItsOrigin()
    {
        using var context = new WorkspaceTestContext();
        var originalA = ConnectionProfile.Create("A", "mongodb://a.test") with { SourceGenerationId = Guid.NewGuid() };
        var originalB = ConnectionProfile.Create("B", "mongodb://b.test") with { SourceGenerationId = Guid.NewGuid() };
        using var a = new WorkspaceTabViewModel(context.Workspace)
        {
            Mode = "Consulta JSON", Profile = originalA, IsConnected = true,
            Database = "a_db", Collection = "a_collection", Text = """{"which":"a"}""", Limit = 7
        };
        using var b = new WorkspaceTabViewModel(context.Workspace)
        {
            Mode = "Consulta JSON", Profile = originalB, IsConnected = true,
            Database = "b_db", Collection = "b_collection", Text = """{"which":"b"}""", Limit = 9
        };
        var startedA = new TaskCompletionSource<(ConnectionProfile Profile, MongoQuery Query)>(TaskCreationOptions.RunContinuationsAsynchronously);
        var startedB = new TaskCompletionSource<(ConnectionProfile Profile, MongoQuery Query)>(TaskCreationOptions.RunContinuationsAsynchronously);
        var releaseA = new TaskCompletionSource<QueryPage>(TaskCreationOptions.RunContinuationsAsynchronously);
        var releaseB = new TaskCompletionSource<QueryPage>(TaskCreationOptions.RunContinuationsAsynchronously);
        context.Mongo.Handler = (method, args) =>
        {
            if (method != nameof(IMongoWorkspaceService.QueryAsync)) throw new NotSupportedException(method);
            var profile = (ConnectionProfile)args[0]!;
            var query = (MongoQuery)args[1]!;
            var token = (CancellationToken)args[2]!;
            if (profile.Id == originalA.Id)
            {
                startedA.SetResult((profile, query));
                return releaseA.Task.WaitAsync(token);
            }

            if (profile.Id != originalB.Id) throw new InvalidOperationException("Unexpected query profile.");
            startedB.SetResult((profile, query));
            return releaseB.Task.WaitAsync(token);
        };

        var deadline = TimeSpan.FromSeconds(5);
        const string docA = """{"result":"only-for-A"}""";
        const string docB = """{"result":"only-for-B"}""";
        Task runB = Task.CompletedTask;
        var runA = a.ExecuteCommand.ExecuteAsync(null);
        try
        {
            var first = await startedA.Task.WaitAsync(deadline);
            a.Profile = originalB;
            a.Database = "changed_db";
            a.Collection = "changed_collection";
            a.Text = "{}";
            a.Limit = 1;
            runB = b.ExecuteCommand.ExecuteAsync(null);
            var second = await startedB.Task.WaitAsync(deadline);
            var expectedA = new MongoQuery("a_db", "a_collection", """{"which":"a"}""", Limit: 7, BatchSize: 100, MaxTimeMs: 30000);
            var expectedB = new MongoQuery("b_db", "b_collection", """{"which":"b"}""", Limit: 9, BatchSize: 100, MaxTimeMs: 30000);

            releaseB.SetResult(new QueryPage([docB], TimeSpan.Zero, false));
            await runB.WaitAsync(deadline);
            Assert.That(a.IsRunning, Is.True);
            Assert.That(a.LastAgentQueryExecution, Is.Null);
            var bSnapshot = b.LastAgentQueryExecution;
            Assert.That(bSnapshot, Is.Not.Null);

            releaseA.SetResult(new QueryPage([docA], TimeSpan.Zero, false));
            await runA.WaitAsync(deadline);
            var aSnapshot = a.LastAgentQueryExecution!;
            var aOrigin = aSnapshot.Origins.Single();
            var bOrigin = bSnapshot!.Origins.Single();
            Assert.Multiple(() =>
            {
                Assert.That(first, Is.EqualTo((originalA, expectedA)));
                Assert.That(second, Is.EqualTo((originalB, expectedB)));
                Assert.That(a.Results, Does.Contain("only-for-A").And.Not.Contain("only-for-B"));
                Assert.That(b.Results, Does.Contain("only-for-B").And.Not.Contain("only-for-A"));
                Assert.That(a.ResultSets.Single().Origin.Profile, Is.SameAs(originalA));
                Assert.That(b.ResultSets.Single().Origin.Profile, Is.SameAs(originalB));
                Assert.That(b.LastAgentQueryExecution, Is.SameAs(bSnapshot));
                Assert.That((aSnapshot.TabId, bSnapshot.TabId), Is.EqualTo((a.Id.ToString("N"), b.Id.ToString("N"))));
                Assert.That(aSnapshot.ExecutionId, Is.Not.EqualTo(bSnapshot.ExecutionId));
                Assert.That((aOrigin.ConnectionId, aOrigin.SourceGenerationId, aOrigin.Database, aOrigin.Collection),
                    Is.EqualTo((originalA.Id, originalA.SourceGenerationId, expectedA.Database, expectedA.Collection)));
                Assert.That((bOrigin.ConnectionId, bOrigin.SourceGenerationId, bOrigin.Database, bOrigin.Collection),
                    Is.EqualTo((originalB.Id, originalB.SourceGenerationId, expectedB.Database, expectedB.Collection)));
                Assert.That((a.History.Single().ProfileId, a.History.Single().ToQuery()), Is.EqualTo((originalA.Id, expectedA)));
                Assert.That((b.History.Single().ProfileId, b.History.Single().ToQuery()), Is.EqualTo((originalB.Id, expectedB)));
            });
        }
        finally
        {
            releaseA.TrySetCanceled();
            releaseB.TrySetCanceled();
            await Task.WhenAll(runA, runB).WaitAsync(deadline);
        }
    }
}
