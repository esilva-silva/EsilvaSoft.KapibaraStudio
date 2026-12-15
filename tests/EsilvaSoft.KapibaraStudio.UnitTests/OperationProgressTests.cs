using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Operations.Abstractions;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

[TestFixture]
public sealed class OperationProgressTests
{
    [Test]
    public async Task QueuedProgressCannotReplaceAnotherOperationsTerminalSnapshot()
    {
        var operations = new ApplicationOperationService();
        using var a = operations.Begin("A", ApplicationOperationPriority.Low);
        using var b = operations.Begin("B", "source", ApplicationOperationPriority.High);
        Assert.That(operations.ActiveOperations, Is.EqualTo(new[] { b.Snapshot, a.Snapshot }));
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        async Task ReportLaterAsync()
        {
            await release.Task;
            a.Report(1, 1, "Tardio");
        }

        var delayed = ReportLaterAsync();
        var changes = new List<ApplicationOperation?>();
        operations.Changed += (_, _) => changes.Add(operations.LastCompleted);
        operations.Cancel(a.Snapshot.Id);
        b.Complete(ApplicationOperationStatus.Success, "B concluída", "suffix");
        var success = b.Snapshot;
        a.Dispose();
        var cancelled = a.Snapshot;
        release.SetResult();
        await delayed.WaitAsync(TimeSpan.FromSeconds(5));

        Assert.Multiple(() =>
        {
            Assert.That(changes, Is.EqualTo(new[] { success, cancelled }));
            Assert.That(success.Status, Is.EqualTo(ApplicationOperationStatus.Success));
            Assert.That(success.DescriptionSource, Is.EqualTo("source"));
            Assert.That(success.DescriptionSuffixSource, Is.EqualTo("suffix"));
            Assert.That(b.Token.IsCancellationRequested, Is.False);
            Assert.That(cancelled.Status, Is.EqualTo(ApplicationOperationStatus.Cancelled));
            Assert.That(a.Snapshot, Is.SameAs(cancelled));
            Assert.That(operations.LastCompleted, Is.SameAs(cancelled));
            Assert.That(operations.ActiveOperations, Is.Empty);
        });
    }

    [Test]
    public void SubscriberCanCancelAtFullProgressBeforeReportReturns()
    {
        var operations = new ApplicationOperationService();
        using var scope = operations.Begin("Copiando", "source", ApplicationOperationPriority.Normal);
        var notifications = 0;
        operations.Changed += (_, _) =>
        {
            notifications++;
            if (operations.ActiveOperations.SingleOrDefault() is { Progress: 100 } current)
                operations.Cancel(current.Id);
        };
        scope.Report(1, 1, "Validando");
        Assert.That(scope.Token.IsCancellationRequested, Is.True);
        scope.Dispose();
        Assert.Multiple(() =>
        {
            Assert.That(notifications, Is.EqualTo(2));
            Assert.That(scope.Snapshot.DescriptionSource, Is.Null);
            Assert.That(scope.Snapshot.Description, Is.EqualTo("Validando"));
            Assert.That(scope.Snapshot.Status, Is.EqualTo(ApplicationOperationStatus.Cancelled));
            Assert.That(scope.Snapshot.CanCancel, Is.False);
        });
    }

    [Test]
    public async Task ConcurrentDisposeAndCancelCannotChangeACompletionWhileItsSubscriberRuns()
    {
        var operations = new ApplicationOperationService();
        using var parent = new CancellationTokenSource();
        using var scope = operations.Begin("A", cancellationToken: parent.Token);
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var release = new ManualResetEventSlim();
        var notifications = 0;
        operations.Changed += (_, _) =>
        {
            Interlocked.Increment(ref notifications);
            entered.TrySetResult();
            if (!release.Wait(TimeSpan.FromSeconds(10))) throw new TimeoutException();
        };
        var completion = Task.Run(() => scope.Complete(ApplicationOperationStatus.Error, "Falha"));
        try
        {
            await entered.Task.WaitAsync(TimeSpan.FromSeconds(5));
            var terminal = operations.LastCompleted;
            operations.Cancel(scope.Snapshot.Id);
            scope.Dispose();
            parent.Cancel();
            scope.Report(1, 1);
            Assert.Multiple(() =>
            {
                Assert.That(scope.Token.IsCancellationRequested, Is.False);
                Assert.That(scope.Snapshot, Is.SameAs(terminal));
                Assert.That(terminal?.Status, Is.EqualTo(ApplicationOperationStatus.Error));
                Assert.That(operations.ActiveOperations, Is.Empty);
                Assert.That(notifications, Is.EqualTo(1));
            });
        }
        finally
        {
            release.Set();
            await completion.WaitAsync(TimeSpan.FromSeconds(5));
        }
    }

    [Test]
    public void ThrowingBeginSubscriberDoesNotStrandAnUnreachableScope()
    {
        var operations = new ApplicationOperationService();
        var failure = new InvalidOperationException("Falha do assinante");
        operations.Changed += (_, _) => throw failure;
        Assert.That(Assert.Throws<InvalidOperationException>(() => operations.Begin("A")), Is.SameAs(failure));
        Assert.That(operations.ActiveOperations, Is.Empty);
    }

    [Test]
    public void ThrowingTerminalSubscriberDoesNotKeepTheParentTokenLinked()
    {
        var operations = new ApplicationOperationService();
        using var parent = new CancellationTokenSource();
        using var scope = operations.Begin("A", cancellationToken: parent.Token);
        var failure = new InvalidOperationException("Falha do assinante");
        operations.Changed += (_, _) => throw failure;
        Assert.That(Assert.Throws<InvalidOperationException>(scope.Dispose), Is.SameAs(failure));
        parent.Cancel();
        Assert.That(scope.Token.IsCancellationRequested, Is.False);
        Assert.That(operations.LastCompleted, Is.SameAs(scope.Snapshot));
    }

    [Test]
    public void ReportingPreservesTheOwnerDescriptionAndCancellationIsScopedToOneOperation()
    {
        var operations = new ApplicationOperationService();
        using var first = operations.Begin("Primeira");
        using var second = operations.Begin("Segunda");
        IOperationProgress progress = first;
        var before = first.Snapshot;
        progress.Report(1, 4);
        var current = operations.ActiveOperations.Single(item => item.Id == before.Id);
        Assert.Multiple(() =>
        {
            Assert.That(current.Progress, Is.EqualTo(25));
            Assert.That(current.Description, Is.EqualTo("Primeira"));
            Assert.That(before.Progress, Is.Null);
            Assert.That(second.Snapshot.Progress, Is.Null);
            Assert.That(progress.Token, Is.EqualTo(first.Token));
        });

        operations.Cancel(before.Id);
        Assert.That(progress.Token.IsCancellationRequested, Is.True);
        Assert.That(second.Token.IsCancellationRequested, Is.False);
        Assert.That(operations.ActiveOperations, Has.Count.EqualTo(2));
        first.Complete(ApplicationOperationStatus.Cancelled);
        Assert.That(operations.ActiveOperations.Single().Id, Is.EqualTo(second.Snapshot.Id));
        second.Complete();
    }

    [TestCase(false, ApplicationOperationStatus.Error)]
    [TestCase(true, ApplicationOperationStatus.Warning)]
    public void LateProgressCannotChangeTheTerminalSnapshotOrNotifySubscribers(
        bool dispose, ApplicationOperationStatus expectedStatus)
    {
        var operations = new ApplicationOperationService();
        using var owner = operations.Begin("Transferindo");
        IOperationProgress progress = owner;
        var notifications = 0;
        operations.Changed += (_, _) => notifications++;
        if (dispose)
            owner.Dispose();
        else
            owner.Complete(ApplicationOperationStatus.Error, "Falhou");

        var terminal = operations.LastCompleted;
        Assert.That(terminal?.Status, Is.EqualTo(expectedStatus));
        Assert.That(notifications, Is.EqualTo(1));
        // Uma conclusão em 100% normalmente é publicada mesmo dentro do intervalo de limitação.
        progress.Report(1, 1);
        Assert.Multiple(() =>
        {
            Assert.That(owner.Snapshot, Is.SameAs(terminal));
            Assert.That(operations.LastCompleted, Is.SameAs(terminal));
            Assert.That(operations.ActiveOperations, Is.Empty);
            Assert.That(notifications, Is.EqualTo(1));
        });
    }
}
