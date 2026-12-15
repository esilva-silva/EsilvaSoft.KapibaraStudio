namespace EsilvaSoft.KapibaraStudio.Application;

public sealed record TextFileRevision(long Length, DateTime LastWriteTimeUtc, string Sha256)
{
    public static TextFileRevision Missing { get; } = new(-1, DateTime.MinValue, "");
}
