using EsilvaSoft.KapibaraStudio.Application;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class AppUpdateRecordingStaging : IAppUpdateStaging
{
    public List<string> Events { get; } = [];
    public byte[] Bytes { get; private set; } = [];
    public bool PackageClosed { get; private set; }
    public bool Committed { get; private set; }
    public int DisposeCount { get; private set; }
    public Exception? WriteFailure { get; init; }
    public Exception? CommitFailure { get; init; }

    public Stream CreatePackageStream()
    {
        Events.Add("open");
        return new AppUpdateRecordingPackageStream(this);
    }

    public void Commit(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Events.Add("commit");
        Assert.That(PackageClosed, Is.True, "The adapter must be able to rename the closed package.");
        if (CommitFailure is { } failure) throw failure;
        Committed = true;
    }

    public void Dispose()
    {
        Events.Add("dispose");
        DisposeCount++;
    }

    public void RecordClose(byte[] bytes)
    {
        Events.Add("close");
        Bytes = bytes;
        PackageClosed = true;
    }
}
