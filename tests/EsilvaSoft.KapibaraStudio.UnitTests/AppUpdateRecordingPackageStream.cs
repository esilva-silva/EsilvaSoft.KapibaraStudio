namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class AppUpdateRecordingPackageStream(AppUpdateRecordingStaging owner) : MemoryStream
{
    public override ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken = default)
    {
        owner.Events.Add("write");
        if (owner.WriteFailure is { } failure) throw failure;
        return base.WriteAsync(buffer, cancellationToken);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) owner.RecordClose(ToArray());
        base.Dispose(disposing);
    }
}
