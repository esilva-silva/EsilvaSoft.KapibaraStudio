using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

[TestFixture]
public sealed class WorkspaceTabExecutionLifetimeTests
{
    private static readonly TimeSpan Deadline = TimeSpan.FromSeconds(5);

    [Test]
    public async Task DisposingOneTabRejectsItsLateQueryWithoutCancellingTheOther()
    {
        using var context = new WorkspaceTestContext();
        var firstProfile = ConnectionProfile.Create("A", "mongodb://a.test");
        var secondProfile = ConnectionProfile.Create("B", "mongodb://b.test");
        using var first = new WorkspaceTabViewModel(context.Workspace);
        using var second = new WorkspaceTabViewModel(context.Workspace);
        Configure(first, firstProfile, "alpha");
        Configure(second, secondProfile, "beta");
        var firstStarted = new TaskCompletionSource<CancellationToken>(TaskCreationOptions.RunContinuationsAsynchronously);
        var secondStarted = new TaskCompletionSource<CancellationToken>(TaskCreationOptions.RunContinuationsAsynchronously);
        var firstReply = new TaskCompletionSource<QueryPage>(TaskCreationOptions.RunContinuationsAsynchronously);
        var secondReply = new TaskCompletionSource<QueryPage>(TaskCreationOptions.RunContinuationsAsynchronously);
        context.Mongo.Handler = (method, args) =>
        {
            if (method != nameof(IMongoWorkspaceService.QueryAsync)) throw new NotSupportedException(method);
            var profile = (ConnectionProfile)args[0]!;
            var token = (CancellationToken)args[2]!;
            if (profile.Id == firstProfile.Id)
            {
                firstStarted.SetResult(token);
                return firstReply.Task; // The driver delivers a reply already in transit despite cancellation.
            }
            if (profile.Id != secondProfile.Id) throw new InvalidOperationException("Unexpected profile.");
            secondStarted.SetResult(token);
            return secondReply.Task;
        };

        var runFirst = first.ExecuteCommand.ExecuteAsync(null);
        Task runSecond = Task.CompletedTask;
        try
        {
            var tokenA = await firstStarted.Task.WaitAsync(Deadline);
            runSecond = second.ExecuteCommand.ExecuteAsync(null);
            var tokenB = await secondStarted.Task.WaitAsync(Deadline);
            Assert.That(tokenA.IsCancellationRequested || tokenB.IsCancellationRequested, Is.False);
            first.Dispose();
            first.Dispose();
            var cancelledAtClose = (tokenA.IsCancellationRequested, tokenB.IsCancellationRequested);

            secondReply.SetResult(new QueryPage(["""{"value":"second-only"}"""], TimeSpan.Zero, false));
            await runSecond.WaitAsync(Deadline);
            var accepted = second.LastAgentQueryExecution;
            Assert.That(accepted, Is.Not.Null);
            firstReply.SetResult(new QueryPage(["""{"value":"late-first"}"""], TimeSpan.Zero, false));
            await runFirst.WaitAsync(Deadline);
            var saved = await context.Repository.GetRecentAsync(firstProfile.Id).WaitAsync(Deadline);

            Assert.Multiple(() =>
            {
                Assert.That(cancelledAtClose, Is.EqualTo((true, false)));
                Assert.That(first.ExecuteCommand.CanExecute(null), Is.False);
                Assert.That(first.ResultSets, Is.Empty);
                Assert.That(first.Results, Does.Not.Contain("late-first"));
                Assert.That(first.History, Is.Empty);
                Assert.That(saved, Is.Empty);
                Assert.That(first.LastAgentQueryExecution, Is.Null);
                Assert.That(first.IsRunning || second.IsRunning, Is.False);
                Assert.That(second.LastAgentQueryExecution, Is.SameAs(accepted));
                Assert.That(second.ResultSets.Single().Origin.Profile, Is.SameAs(secondProfile));
                Assert.That(second.Results, Does.Contain("second-only").And.Not.Contain("late-first"));
                Assert.That(second.History.Single().ProfileId, Is.EqualTo(secondProfile.Id));
                Assert.That(context.Workspace.Operations.ActiveOperations, Is.Empty);
                Assert.That(context.Workspace.Operations.LastCompleted?.Status, Is.EqualTo(ApplicationOperationStatus.Cancelled));
            });
        }
        finally
        {
            firstReply.TrySetCanceled();
            secondReply.TrySetCanceled();
            await Task.WhenAll(runFirst, runSecond).WaitAsync(Deadline);
        }
    }

    [Test]
    public async Task IdleSubscriberStartingANewQueryCannotReceiveThePreviousExecutionSnapshot()
    {
        using var context = new WorkspaceTestContext();
        using var tab = new WorkspaceTabViewModel(context.Workspace);
        Configure(tab, ConnectionProfile.Create("A", "mongodb://a.test"), "alpha");
        var firstReply = new TaskCompletionSource<QueryPage>(TaskCreationOptions.RunContinuationsAsynchronously);
        var nextReply = new TaskCompletionSource<QueryPage>(TaskCreationOptions.RunContinuationsAsynchronously);
        context.Mongo.Handler = (_, args) => ((MongoQuery)args[1]!).Database == "alpha" ? firstReply.Task : nextReply.Task;
        var first = tab.ExecuteCommand.ExecuteAsync(null);
        Task? next = null;
        void StartNext(object? sender, System.ComponentModel.PropertyChangedEventArgs args)
        {
            if (args.PropertyName != nameof(tab.IsRunning) || tab.IsRunning) return;
            tab.PropertyChanged -= StartNext;
            tab.Database = "beta";
            next = tab.ExecuteCommand.ExecuteAsync(null);
        }
        tab.PropertyChanged += StartNext;
        try
        {
            firstReply.SetResult(new QueryPage(["""{"value":"previous"}"""], TimeSpan.Zero, false));
            await first.WaitAsync(Deadline);
            Assert.That(next, Is.Not.Null);
            Assert.That(tab.IsRunning, Is.True);
            Assert.That(tab.LastAgentQueryExecution, Is.Null);
            nextReply.SetResult(new QueryPage(["""{"value":"current"}"""], TimeSpan.Zero, false));
            await next!.WaitAsync(Deadline);
            Assert.That(tab.LastAgentQueryExecution!.Origins.Single().Database, Is.EqualTo("beta"));
            Assert.That(tab.Results, Does.Contain("current").And.Not.Contain("previous"));
        }
        finally
        {
            tab.PropertyChanged -= StartNext;
            nextReply.TrySetCanceled();
            if (next is not null) await next.WaitAsync(Deadline);
        }
    }

    [Test]
    public async Task TabRemovedByOperationStartedSubscriberNeverDispatchesTheQuery()
    {
        using var context = new WorkspaceTestContext();
        using var workspace = new WorkspaceViewModel(context.Workspace, context.Repository);
        workspace.NewTabCommand.Execute(null);
        var tab = workspace.ActiveTab!;
        Configure(tab, ConnectionProfile.Create("A", "mongodb://a.test"), "alpha");
        var invocations = 0;
        context.Mongo.Handler = (_, _) =>
        {
            invocations++;
            return Task.FromResult(new QueryPage([], TimeSpan.Zero, false));
        };
        var operations = context.Workspace.Operations;
        void RemoveBeforeDispatch(object? sender, EventArgs args)
        {
            operations.Changed -= RemoveBeforeDispatch;
            workspace.RemoveTab(tab);
        }
        operations.Changed += RemoveBeforeDispatch;
        try
        {
            await tab.ExecuteCommand.ExecuteAsync(null).WaitAsync(Deadline);
        }
        finally
        {
            operations.Changed -= RemoveBeforeDispatch;
        }
        Assert.Multiple(() =>
        {
            Assert.That(workspace.Tabs, Is.Empty);
            Assert.That(invocations, Is.Zero);
            Assert.That(tab.LastAgentQueryExecution, Is.Null);
            Assert.That(tab.IsRunning, Is.False);
            Assert.That(operations.ActiveOperations, Is.Empty);
            Assert.That(operations.LastCompleted?.Status, Is.EqualTo(ApplicationOperationStatus.Cancelled));
        });
    }

    private static void Configure(WorkspaceTabViewModel tab, ConnectionProfile profile, string database)
    {
        tab.Mode = "Consulta JSON";
        tab.Profile = profile;
        tab.Database = database;
        tab.Collection = "items";
        tab.Text = "{}";
        tab.IsConnected = true;
    }
}
