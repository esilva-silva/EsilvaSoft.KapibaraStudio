namespace EsilvaSoft.KapibaraStudio.Application;

/// <summary>
/// Exclusive staging transaction. Disposing an uncommitted transaction discards its package and payload.
/// The consumer verifies the downloaded checksum before committing.
/// </summary>
public interface IAppUpdateStaging : IDisposable
{
    Stream CreatePackageStream();
    void Commit(CancellationToken cancellationToken);
}
