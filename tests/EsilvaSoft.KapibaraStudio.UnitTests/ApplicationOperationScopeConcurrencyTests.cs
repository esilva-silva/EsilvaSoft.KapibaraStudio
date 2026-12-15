using EsilvaSoft.KapibaraStudio.Application;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

[TestFixture]
public sealed class ApplicationOperationScopeConcurrencyTests
{
    [Test]
    public async Task PendingCancellationCallbackCannotRepublishAfterConcurrentCompletionAndDisposal()
    {
        var operations = new ApplicationOperationService();
        using var parent = new CancellationTokenSource();
        using var a = operations.Begin("A", cancellationToken: parent.Token);
        using var b = operations.Begin("B", cancellationToken: parent.Token);
        var notifications = 0;
        operations.Changed += (_, _) => Interlocked.Increment(ref notifications);
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var finished = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var release = new ManualResetEventSlim();
        using var registration = a.Token.Register(() =>
        {
            entered.SetResult();
            try
            {
                if (!release.Wait(TimeSpan.FromSeconds(10))) throw new TimeoutException();
                a.Report(1, 1, "Progresso tardio");
                a.Complete(ApplicationOperationStatus.Error, "Falha tardia");
                finished.SetResult();
            }
            catch (Exception exception)
            {
                finished.SetException(exception);
            }
        });

        ApplicationOperation cancelled;
        ApplicationOperation success;
        try
        {
            operations.Cancel(a.Snapshot.Id);
            await entered.Task.WaitAsync(TimeSpan.FromSeconds(5));
            Assert.That(a.Token.IsCancellationRequested, Is.True);
            await CompleteAndDisposeAsync(a).WaitAsync(TimeSpan.FromSeconds(5));
            cancelled = a.Snapshot;
            Assert.That(cancelled.Status, Is.EqualTo(ApplicationOperationStatus.Cancelled));
            Assert.That(operations.LastCompleted, Is.SameAs(cancelled));
            Assert.That(notifications, Is.EqualTo(1));
            Assert.That(operations.ActiveOperations.Single(), Is.SameAs(b.Snapshot));
            Assert.That(b.Token.IsCancellationRequested, Is.False);

            b.Report(1, 1);
            b.Complete();
            success = b.Snapshot;
            b.Dispose();
            parent.Cancel();
            Assert.That(operations.LastCompleted, Is.SameAs(success));
            Assert.That(notifications, Is.EqualTo(3));
        }
        finally
        {
            release.Set();
            await finished.Task.WaitAsync(TimeSpan.FromSeconds(5));
        }

        Assert.Multiple(() =>
        {
            Assert.That(a.Snapshot, Is.SameAs(cancelled));
            Assert.That(b.Snapshot, Is.SameAs(success));
            Assert.That(success.Status, Is.EqualTo(ApplicationOperationStatus.Success));
            Assert.That(success.Progress, Is.EqualTo(100));
            Assert.That(b.Token.IsCancellationRequested, Is.False);
            Assert.That(operations.ActiveOperations, Is.Empty);
            Assert.That(operations.LastCompleted, Is.SameAs(success));
            Assert.That(notifications, Is.EqualTo(3));
        });
    }

    private static Task CompleteAndDisposeAsync(ApplicationOperationScope scope)
    {
        var start = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        async Task AfterStartAsync(Action finish)
        {
            await start.Task.ConfigureAwait(false);
            finish();
        }

        var complete = AfterStartAsync(() => scope.Complete(ApplicationOperationStatus.Cancelled));
        var dispose = AfterStartAsync(scope.Dispose);
        start.SetResult();
        return Task.WhenAll(complete, dispose);
    }
}
