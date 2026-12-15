using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;
using EsilvaSoft.KapibaraStudio.Infrastructure;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

[TestFixture]
public sealed class ConsoleWorkspaceTests
{
    [Test] public async Task ConsoleTabsKeepCapturedDestinationAndCancelIndependently()
    {
        using var context = new WorkspaceTestContext();
        var aProfile = ConnectionProfile.Create("A", "mongodb://a"); var bProfile = ConnectionProfile.Create("B", "mongodb://b");
        var startedA = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var startedB = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var responseA = new TaskCompletionSource<QueryPage>(TaskCreationOptions.RunContinuationsAsynchronously);
        var responseB = new TaskCompletionSource<QueryPage>(TaskCreationOptions.RunContinuationsAsynchronously);
        context.Mongo.Handler = (method, args) => {
            var query = (MongoQuery)args[1]!;
            if (query.Database == "a") { startedA.TrySetResult(); return responseA.Task.WaitAsync((CancellationToken)args[2]!); }
            Assert.That(query.Database, Is.EqualTo("b")); startedB.TrySetResult(); return responseB.Task.WaitAsync((CancellationToken)args[2]!);
        };
        var a = new WorkspaceTabViewModel(context.Workspace) { Profile = aProfile, Database = "a", IsConnected = true, Text = "db.Customers.find({})" };
        var b = new WorkspaceTabViewModel(context.Workspace) { Profile = bProfile, Database = "b", IsConnected = true, Text = "db.Customers.find({})" };
        var runA = a.ExecuteCommand.ExecuteAsync(null); var runB = b.ExecuteCommand.ExecuteAsync(null);
        await Task.WhenAll(startedA.Task, startedB.Task).WaitAsync(TimeSpan.FromSeconds(5));
        a.Database = "changed-after-start";
        responseB.SetResult(new(["{\"_id\":2,\"side\":\"B\"}"], TimeSpan.Zero, false)); await runB;
        Assert.That(b.Results, Does.Contain("B")); Assert.That(a.IsRunning, Is.True);
        a.CancelCommand.Execute(null); await runA;
        Assert.That(a.Status, Is.EqualTo("Cancelado")); Assert.That(b.Results, Does.Contain("B"));
        Assert.That(b.SelectedConsoleResult!.SourceProfile!.Id, Is.EqualTo(bProfile.Id));
        var entries = await context.Repository.GetConsoleHistoryAsync();
        Assert.That(entries.Single(e => e.ProfileId == aProfile.Id).Database, Is.EqualTo("a"));
    }

    [TestCase(ApplicationOperationStatus.Success, "statusSuccess", false)]
    [TestCase(ApplicationOperationStatus.Cancelled, "statusCancelled", false)]
    [TestCase(ApplicationOperationStatus.Error, "statusError", false)]
    [TestCase(ApplicationOperationStatus.Cancelled, "statusCancelled", true)]
    public async Task ReverseCompletionKeepsResultsAndCancellationWithTheirOrigin(
        ApplicationOperationStatus firstOutcome, string firstStatusKey, bool closeWorkspaceWhileFirstIsPending)
    {
        var deadline = TimeSpan.FromSeconds(10);
        using var context = new WorkspaceTestContext();
        var repository = context.Repository;
        var mongo = (IMongoWorkspaceService)context.Mongo;
        var secrets = new SessionConnectionSecretStore();
        var sessions = new ControlledConsoleSessions(deadline);
        var runtime = new ConsoleRuntime(repository, repository, secrets, sessions, repository, repository);
        var service = new WorkspaceService(repository, repository, repository, repository, repository, mongo,
            new MemoryTextFiles(), secrets, repository, new ExplorerMetadataService(mongo), runtime, repository);
        using var workspace = new WorkspaceViewModel(service, repository);
        await workspace.InitializeAsync();

        var firstProfile = ConnectionProfile.Create("Primeira", "mongodb://first.test");
        var secondProfile = ConnectionProfile.Create("Segunda", "mongodb://second.test");
        await workspace.OpenConnectionAsync(firstProfile);
        await workspace.OpenConnectionAsync(secondProfile);
        var firstBank = workspace.Roots.Single(root => root.Profile.Id == firstProfile.Id).Children.Single(node => node.Database == "loja");
        var secondBank = workspace.Roots.Single(root => root.Profile.Id == secondProfile.Id).Children.Single(node => node.Database == "auditoria");
        await firstBank.LoadAsync();
        await secondBank.LoadAsync();
        var firstNode = firstBank.Children.Single(node => node.Collection == "clientes");
        var secondNode = secondBank.Children.Single(node => node.Collection == "pedidos");
        workspace.OpenCollection(firstNode);
        var first = workspace.ActiveTab!;
        first.Text = "db.clientes.find({ marker: 'first' }).limit(7)";
        workspace.OpenCollection(secondNode);
        var second = workspace.ActiveTab!;
        second.Text = "db.pedidos.find({ marker: 'second' }).limit(9)";
        workspace.SelectedNode = firstNode;

        Task runSecond = Task.CompletedTask;
        var runFirst = first.ExecuteCommand.ExecuteAsync(null);
        try
        {
            var firstCall = await sessions.First.Started.Task.WaitAsync(deadline);
            runSecond = second.ExecuteCommand.ExecuteAsync(null);
            var secondCall = await sessions.Second.Started.Task.WaitAsync(deadline);
            AssertRequest(firstCall.Operation, firstProfile.Id, "loja", "clientes", "first", 7);
            AssertRequest(secondCall.Operation, secondProfile.Id, "auditoria", "pedidos", "second", 9);

            workspace.SelectedNode = firstBank.Children.Single(node => node.Collection == "pedidos");
            workspace.ActiveTab = first;
            Assert.That((first.Profile!.Id, first.Database, first.Collection), Is.EqualTo((firstProfile.Id, "loja", "clientes")));
            Assert.That((second.Profile!.Id, second.Database, second.Collection), Is.EqualTo((secondProfile.Id, "auditoria", "pedidos")));
            Assert.That(service.Operations.ActiveOperations, Has.Count.EqualTo(2));
            Assert.Throws<InvalidOperationException>(() => workspace.RemoveTab(first));

            if (firstOutcome == ApplicationOperationStatus.Cancelled && !closeWorkspaceWhileFirstIsPending)
            {
                first.CancelCommand.Execute(null);
                Assert.That(firstCall.Token.IsCancellationRequested, Is.True);
                Assert.That(secondCall.Token.IsCancellationRequested, Is.False);
            }

            sessions.Second.Reply.SetResult("{\"value\":[{\"side\":\"second-result\"}],\"truncated\":false}");
            await runSecond.WaitAsync(deadline);
            AssertResult(second, secondProfile.Id, "auditoria", "pedidos", "second-result");
            var secondResults = second.Results;
            Assert.That(second.Status, Is.EqualTo(LocalizationViewModel.Current.Resolve("statusSuccess")));
            Assert.That(service.Operations.LastCompleted?.Status, Is.EqualTo(ApplicationOperationStatus.Success));
            Assert.That(first.ConsoleResults, Is.Empty);
            Assert.That(first.IsRunning, Is.True);
            Assert.That(service.Operations.ActiveOperations, Has.Count.EqualTo(1));
            Assert.That((sessions.First.DisposeCount, sessions.Second.DisposeCount), Is.EqualTo((0, 1)));

            workspace.ActiveTab = second;
            if (closeWorkspaceWhileFirstIsPending)
            {
                Assert.That(firstCall.Token.IsCancellationRequested, Is.False);
                workspace.Dispose();
                Assert.That(firstCall.Token.IsCancellationRequested, Is.True);
                Assert.That((sessions.First.DisposeCount, sessions.Second.DisposeCount), Is.EqualTo((0, 1)));
            }
            if (firstOutcome == ApplicationOperationStatus.Error)
                sessions.First.Reply.SetException(new InvalidOperationException("falha controlada da primeira consulta"));
            else
                sessions.First.Reply.SetResult("{\"value\":[{\"side\":\"first-result\"}],\"truncated\":false}");
            await runFirst.WaitAsync(deadline);

            if (firstOutcome == ApplicationOperationStatus.Success)
                AssertResult(first, firstProfile.Id, "loja", "clientes", "first-result");
            else
            {
                Assert.That(first.ConsoleResults, Is.Empty);
                Assert.That(first.Results, Does.Not.Contain("first-result"));
            }
            if (firstOutcome == ApplicationOperationStatus.Error)
                Assert.That(first.Errors, Does.Contain("falha controlada da primeira consulta"));
            Assert.That(first.Status, Is.EqualTo(LocalizationViewModel.Current.Resolve(firstStatusKey)));
            Assert.That(service.Operations.LastCompleted?.Status, Is.EqualTo(firstOutcome));
            Assert.That(first.IsRunning || second.IsRunning, Is.False);
            Assert.That(service.Operations.ActiveOperations, Is.Empty);
            if (!closeWorkspaceWhileFirstIsPending)
            {
                workspace.RemoveTab(first);
                Assert.That(workspace.Tabs, Does.Not.Contain(first));
                Assert.That(workspace.ActiveTab, Is.SameAs(second));
            }
            Assert.That(second.Results, Is.EqualTo(secondResults));
            Assert.That(second.Errors, Is.Empty);
            Assert.That(second.Status, Is.EqualTo(LocalizationViewModel.Current.Resolve("statusSuccess")));
            AssertResult(second, secondProfile.Id, "auditoria", "pedidos", "second-result");
            Assert.That((sessions.First.DisposeCount, sessions.Second.DisposeCount), Is.EqualTo((1, 1)));
        }
        finally
        {
            sessions.First.Reply.TrySetCanceled();
            sessions.Second.Reply.TrySetCanceled();
            await Task.WhenAll(runFirst, runSecond).WaitAsync(deadline);
        }
    }

    private static void AssertRequest(ConsoleOperation operation, Guid profile, string database, string collection, string marker, int limit)
    {
        using var arguments = JsonDocument.Parse(operation.ArgumentsJson);
        Assert.That((operation.ProfileId, operation.Database, operation.Collection, operation.Method),
            Is.EqualTo((profile, database, collection, "find")));
        Assert.That(arguments.RootElement[0].GetProperty("marker").GetString(), Is.EqualTo(marker));
        Assert.That(arguments.RootElement[2].GetProperty("limit").GetInt32(), Is.EqualTo(limit));
    }

    private static void AssertResult(WorkspaceTabViewModel tab, Guid profile, string database, string collection, string marker)
    {
        var result = tab.ConsoleResults.Single();
        Assert.That((result.SourceProfile?.Id, result.Database, result.Collection), Is.EqualTo(((Guid?)profile, database, collection)));
        Assert.That(result.Json, Does.Contain(marker));
        Assert.That(tab.Results, Does.Contain(marker));
    }

    [Test] public async Task LegacyDraftBecomesConsoleWithoutExecutionOrLosingQueryOptions()
    {
        using var context = new WorkspaceTestContext();
        var profile = ConnectionProfile.Create("Dev", "mongodb://host");
        var draft = new WorkspaceDraft { ProfileId = profile.Id, Mode = "Consulta JSON", Database = "db", Collection = "customer-history", Text = "{\"Active\":true}", Projection = "{\"Name\":1}", Sort = "{\"Name\":-1}", Skip = 20, Limit = 10, TargetHost = "host:27017" };
        var tab = new WorkspaceTabViewModel(context.Workspace); tab.Restore(draft, profile);
        Assert.That(tab.Mode, Is.EqualTo("Console")); Assert.That(tab.IsConnected, Is.False);
        Assert.That(tab.Text, Does.Contain(".project({\"Name\":1})").And.Contain(".sort({\"Name\":-1})").And.Contain(".skip(20).limit(10)"));
        Assert.That(tab.Context, Is.EqualTo("Dev › db")); Assert.That(tab.IsDirty, Is.True);
        await context.Repository.SaveSessionAsync(new WorkspaceSession { Tabs = [tab.Snapshot()] });
        var restored = (await context.Repository.LoadSessionAsync()).Tabs.Single();
        Assert.That(restored.TargetHost, Is.EqualTo("host:27017")); Assert.That(restored.Text, Is.EqualTo(tab.Text));
    }
}
