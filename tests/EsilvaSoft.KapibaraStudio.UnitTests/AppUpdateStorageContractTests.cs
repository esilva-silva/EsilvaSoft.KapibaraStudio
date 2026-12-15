using System.Net;
using System.Security.Cryptography;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Infrastructure;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

[TestFixture]
public sealed class AppUpdateStorageContractTests
{
    private static byte[] Package => [1, 2, 3, 4];
    private static readonly string[] CommittedPackageEvents = ["open", "write", "close", "commit", "dispose"];
    private static readonly string[] RejectedPackageEvents = ["open", "write", "close", "dispose"];
    private static readonly AppUpdateOptions Options = new(AppUpdateAvailability.Supported, AppVersion.Parse("0.5.0"),
        "win-x64", "application", "EsilvaSoft.KapibaraStudio.Desktop.exe", "updates", new Uri("https://api.test/releases"));

    [Test]
    public async Task ChecksumListingSupportsReleaseWithoutGitHubDigest()
    {
        var storage = new AppUpdateRecordingStorage();
        using var service = new GitHubAppUpdateService(Options, storage, new AppUpdateDownloadRouteHandler((request, _) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = request.RequestUri!.AbsolutePath.EndsWith("SHA256SUMS.txt", StringComparison.Ordinal)
                ? new StringContent($"{Convert.ToHexStringLower(SHA256.HashData(Package))}  package.zip\n")
                : new ByteArrayContent(Package) })));
        using var operation = new ApplicationOperationService().Begin("Baixando");
        await service.DownloadAsync(Release() with { Sha256 = null, ChecksumsUrl = new Uri("https://download.test/SHA256SUMS.txt") }, operation);
        Assert.That(storage.Session.Committed, Is.True);
    }

    [TestCase(false)]
    [TestCase(true)]
    public void TimeoutBeforePackageBodyOrDuringChecksumIsVisibleAndDiscardsStaging(bool checksum)
    {
        var storage = new AppUpdateRecordingStorage();
        using var operation = new ApplicationOperationService().Begin("Baixando");
        using var service = new GitHubAppUpdateService(Options, storage, new AppUpdateDownloadRouteHandler((_, token) =>
        {
            Assert.That(token.CanBeCanceled, Is.True);
            Assert.That(token, Is.Not.EqualTo(operation.Token), "The HTTP phase has a deadline separate from caller cancellation.");
            throw new TaskCanceledException("Simulated HTTP timeout");
        }));
        var release = checksum ? Release() with { Sha256 = null, ChecksumsUrl = new Uri("https://download.test/SHA256SUMS.txt") } : Release();
        Assert.ThrowsAsync<TimeoutException>(() => service.DownloadAsync(release, operation));
        Assert.That(storage.Session.DisposeCount, Is.EqualTo(1));
        Assert.That(storage.Session.Committed, Is.False);
    }

    [Test]
    public void CancellationDuringChecksumRemainsCancellationAndDiscardsStaging()
    {
        var storage = new AppUpdateRecordingStorage();
        using var cancellation = new CancellationTokenSource();
        using var operation = new ApplicationOperationService().Begin("Baixando", cancellationToken: cancellation.Token);
        using var service = new GitHubAppUpdateService(Options, storage, new AppUpdateDownloadRouteHandler((_, token) =>
        {
            cancellation.Cancel();
            token.ThrowIfCancellationRequested();
            throw new InvalidOperationException("unreachable");
        }));
        Assert.CatchAsync<OperationCanceledException>(() => service.DownloadAsync(
            Release() with { Sha256 = null, ChecksumsUrl = new Uri("https://download.test/SHA256SUMS.txt") }, operation));
        Assert.That(storage.Session.DisposeCount, Is.EqualTo(1));
        Assert.That(storage.Session.Committed, Is.False);
    }

    [Test]
    public async Task VerifiedDownloadClosesPackageBeforeCommitAndUsesCapturedInstallation()
    {
        var storage = new AppUpdateRecordingStorage();
        using var service = new GitHubAppUpdateService(Options, storage, new AppUpdatePackageHandler(Package));
        var operations = new ApplicationOperationService();
        using var operation = operations.Begin("Baixando");
        var release = Release();
        Assert.That((await service.DownloadAsync(release, operation)).Version, Is.EqualTo(release.Version));
        Assert.Multiple(() =>
        {
            Assert.That(storage.Installation, Is.SameAs(Options));
            Assert.That(storage.Release, Is.SameAs(release));
            Assert.That(storage.Session.Bytes, Is.EqualTo(Package));
            Assert.That(storage.Session.Committed, Is.True);
            Assert.That(storage.Session.DisposeCount, Is.EqualTo(1));
            Assert.That(storage.Session.Events, Is.EqualTo(CommittedPackageEvents));
            Assert.That(operations.ActiveOperations.Single().Id, Is.EqualTo(operation.Snapshot.Id));
            Assert.That(operation.Snapshot.Progress, Is.EqualTo(100));
            Assert.That(operation.Snapshot.Status, Is.EqualTo(ApplicationOperationStatus.Running));
            Assert.That(operations.LastCompleted, Is.Null);
        });
        operation.Complete();
        Assert.That(operations.LastCompleted?.Status, Is.EqualTo(ApplicationOperationStatus.Success));
    }

    [Test]
    public void CancellationFromProgressClosesTheOpenPackageButLeavesCompletionToTheCaller()
    {
        var storage = new AppUpdateRecordingStorage();
        using var service = new GitHubAppUpdateService(Options, storage, new AppUpdatePackageHandler(Package));
        var operations = new ApplicationOperationService();
        using var operation = operations.Begin("Baixando");
        var id = operation.Snapshot.Id;
        operations.Changed += (_, _) =>
        {
            if (operation.Snapshot is { Status: ApplicationOperationStatus.Running, Progress: 100 })
                operations.Cancel(id);
        };

        Assert.CatchAsync<OperationCanceledException>(() => service.DownloadAsync(Release(), operation));
        Assert.Multiple(() =>
        {
            Assert.That(operation.Token.IsCancellationRequested, Is.True);
            Assert.That(storage.Session.Events, Is.EqualTo(RejectedPackageEvents));
            Assert.That(storage.Session.Bytes, Is.EqualTo(Package));
            Assert.That(operations.ActiveOperations.Single().Id, Is.EqualTo(id));
            Assert.That(operations.LastCompleted, Is.Null);
        });
        operation.Complete(ApplicationOperationStatus.Cancelled);
        Assert.That(operations.ActiveOperations, Is.Empty);
        Assert.That(operations.LastCompleted?.Status, Is.EqualTo(ApplicationOperationStatus.Cancelled));
    }

    [Test]
    public void HashMismatchDisposesStagingWithoutExtractingOrPublishingPendingState()
    {
        var storage = new AppUpdateRecordingStorage();
        using var service = new GitHubAppUpdateService(Options, storage, new AppUpdatePackageHandler(Package));
        using var operation = new ApplicationOperationService().Begin("Baixando");
        Assert.ThrowsAsync<InvalidDataException>(() => service.DownloadAsync(Release(new string('0', 64)), operation));
        Assert.Multiple(() =>
        {
            Assert.That(storage.Session.Committed, Is.False);
            Assert.That(storage.Session.DisposeCount, Is.EqualTo(1));
            Assert.That(storage.Session.PackageClosed, Is.True);
            Assert.That(storage.Session.Events, Is.EqualTo(RejectedPackageEvents));
        });
    }

    [Test]
    public void StorageWriteFailureDiscardsTransactionAndPreservesError()
    {
        var storage = new AppUpdateRecordingStorage { Session = new AppUpdateRecordingStaging { WriteFailure = new IOException("disk full") } };
        using var service = new GitHubAppUpdateService(Options, storage, new AppUpdatePackageHandler(Package));
        using var operation = new ApplicationOperationService().Begin("Baixando");
        Assert.That(Assert.ThrowsAsync<IOException>(() => service.DownloadAsync(Release(), operation))?.Message, Is.EqualTo("disk full"));
        Assert.That(storage.Session.DisposeCount, Is.EqualTo(1));
        Assert.That(storage.Session.Committed, Is.False);
    }

    [Test]
    public void ExtractionFailureDiscardsTransactionAndPreservesError()
    {
        var storage = new AppUpdateRecordingStorage { Session = new AppUpdateRecordingStaging { CommitFailure = new InvalidDataException("invalid archive") } };
        using var service = new GitHubAppUpdateService(Options, storage, new AppUpdatePackageHandler(Package));
        using var operation = new ApplicationOperationService().Begin("Baixando");
        Assert.That(Assert.ThrowsAsync<InvalidDataException>(() => service.DownloadAsync(Release(), operation))?.Message,
            Is.EqualTo("invalid archive"));
        Assert.That(storage.Session.DisposeCount, Is.EqualTo(1));
        Assert.That(storage.Session.Committed, Is.False);
    }

    [Test]
    public void CallerCancellationClosesPackageAndDiscardsTransaction()
    {
        using var cancellation = new CancellationTokenSource();
        var storage = new AppUpdateRecordingStorage();
        using var service = new GitHubAppUpdateService(Options, storage, new AppUpdatePackageHandler(Package, () => cancellation.Cancel()));
        using var operation = new ApplicationOperationService().Begin("Baixando", cancellationToken: cancellation.Token);
        Assert.CatchAsync<OperationCanceledException>(() => service.DownloadAsync(Release(), operation));
        Assert.That(storage.Session.DisposeCount, Is.EqualTo(1));
        Assert.That(storage.Session.Committed, Is.False);
    }

    [Test]
    public void ConcurrentStagingRefusalIsVisibleAndDoesNotDisposeAnotherOperation()
    {
        var storage = new AppUpdateRecordingStorage { BeginFailure = new IOException("another staging operation owns the lease") };
        using var service = new GitHubAppUpdateService(Options, storage, new AppUpdatePackageHandler(Package));
        using var operation = new ApplicationOperationService().Begin("Baixando");
        Assert.ThrowsAsync<IOException>(() => service.DownloadAsync(Release(), operation));
        Assert.That(storage.Session.DisposeCount, Is.Zero);
        Assert.That(storage.Session.Committed, Is.False);
    }

    [Test]
    public async Task HashFailureDisposesOnlyItsTransactionWhileAnotherDownloadIsInFlight()
    {
        var waitingForPackage = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var releasePackage = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var deadline = TimeSpan.FromSeconds(10);
        var failed = new AppUpdateRecordingStaging();
        var other = new AppUpdateRecordingStaging();
        var otherOptions = Options with { UpdatesDirectory = "updates-other" };
        var storage = new AppUpdateRecordingStorage
        {
            SessionForInstallation = installation => installation.UpdatesDirectory == otherOptions.UpdatesDirectory ? other : failed
        };
        using var firstService = new GitHubAppUpdateService(Options, storage, new AppUpdatePackageHandler(Package));
        using var otherService = new GitHubAppUpdateService(otherOptions, storage, new AppUpdateDownloadRouteHandler(async (request, token) =>
        {
            Assert.That(request.RequestUri, Is.EqualTo(new Uri("https://download.test/package.zip")));
            waitingForPackage.SetResult();
            await releasePackage.Task.WaitAsync(deadline, token);
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(Package) };
        }));
        using var firstOperation = new ApplicationOperationService().Begin("Baixando primeiro pacote");
        using var otherOperation = new ApplicationOperationService().Begin("Baixando outro pacote");
        var release = Release();
        var otherDownload = otherService.DownloadAsync(release, otherOperation);
        try
        {
            await waitingForPackage.Task.WaitAsync(deadline);
            Assert.That(storage.Installation, Is.SameAs(otherOptions));
            Assert.That(storage.Release, Is.SameAs(release));
            Assert.ThrowsAsync<InvalidDataException>(() => firstService.DownloadAsync(Release(new string('0', 64)), firstOperation));
            Assert.Multiple(() =>
            {
                Assert.That(failed.Events, Is.EqualTo(RejectedPackageEvents));
                Assert.That(failed.DisposeCount, Is.EqualTo(1));
                Assert.That(otherDownload.IsCompleted, Is.False);
                Assert.That(other.Events, Is.Empty);
                Assert.That(other.DisposeCount, Is.Zero);
            });
        }
        finally
        {
            releasePackage.TrySetResult();
            await otherDownload.WaitAsync(deadline);
        }

        Assert.Multiple(() =>
        {
            Assert.That(other.Committed, Is.True);
            Assert.That(other.Bytes, Is.EqualTo(Package));
            Assert.That(other.Events, Is.EqualTo(CommittedPackageEvents));
            Assert.That((failed.DisposeCount, other.DisposeCount), Is.EqualTo((1, 1)));
        });
    }

    [TestCase(AppUpdateAvailability.Supported)]
    [TestCase(AppUpdateAvailability.ManualOnly)]
    public void PendingStateComesFromInjectedStorageUsingTheOriginalInstallation(AppUpdateAvailability availability)
    {
        var expected = new StagedAppUpdate(AppVersion.Parse("0.6.0"), "previous replacement failed");
        var storage = new AppUpdateRecordingStorage { Pending = expected };
        var options = Options with { Availability = availability, TargetDirectory = "captured-application", UpdatesDirectory = "captured-updates" };
        using var service = new GitHubAppUpdateService(options, storage, new AppUpdatePackageHandler(Package));
        Assert.That(service.GetStagedUpdate(), Is.SameAs(expected));
        Assert.That(storage.PendingReads.Single(), Is.SameAs(options));
    }

    [Test]
    public void DisabledInstallationNeverReadsPendingStorage()
    {
        var storage = new AppUpdateRecordingStorage { Pending = new StagedAppUpdate(AppVersion.Parse("0.6.0"), null) };
        using var service = new GitHubAppUpdateService(Options with { Availability = AppUpdateAvailability.Disabled }, storage, new AppUpdatePackageHandler(Package));
        Assert.That(service.GetStagedUpdate(), Is.Null);
        Assert.That(storage.PendingReads, Is.Empty);
    }

    [Test]
    public void PackageManagedInstallationNeverStagesNorReportsAPendingPackage()
    {
        var storage = new AppUpdateRecordingStorage { Pending = new StagedAppUpdate(AppVersion.Parse("0.6.0"), null) };
        var options = Options with { Availability = AppUpdateAvailability.PackageManaged, Rid = "linux-x64", PackageManager = LinuxPackageManager.Dnf };
        using var service = new GitHubAppUpdateService(options, storage, new AppUpdatePackageHandler(Package));
        using var operation = new ApplicationOperationService().Begin("Baixando");
        Assert.ThrowsAsync<InvalidOperationException>(() => service.DownloadAsync(Release(), operation));
        Assert.Multiple(() =>
        {
            Assert.That(storage.Installation, Is.Null, "Staging never starts for files owned by a package manager.");
            Assert.That(service.GetStagedUpdate(), Is.Null, "A leftover package must not offer Restart.");
            Assert.That(storage.PendingReads, Is.Empty, "The pending state is never read for a package-managed installation.");
            Assert.That(service.PackageManager, Is.EqualTo(LinuxPackageManager.Dnf));
            Assert.That(service.Rid, Is.EqualTo("linux-x64"));
        });
        using var selfUpdating = new GitHubAppUpdateService(Options with { PackageManager = LinuxPackageManager.Apt }, storage, new AppUpdatePackageHandler(Package));
        Assert.That(selfUpdating.PackageManager, Is.Null, "Only a PackageManaged installation reports its manager.");
    }

    private static AppUpdateRelease Release(string? hash = null) => new(AppVersion.Parse("0.6.0"),
        "v0.6.0", "package.zip", new Uri("https://download.test/package.zip"), Package.Length,
        hash ?? Convert.ToHexStringLower(SHA256.HashData(Package)), new Uri("https://github.test/release"), null);
}
