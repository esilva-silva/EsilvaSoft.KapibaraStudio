using System.Collections.Concurrent;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Infrastructure;
using MongoDB.Driver;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class CredentialStore(Func<SecretReference, CancellationToken, Task<SecretStoreResult<string>>> read) : ISecretStore
{
    public ConcurrentQueue<SecretReference> Reads { get; } = new();
    public Task<SecretStoreResult<string>> GetAsync(SecretReference reference, CancellationToken cancellationToken = default)
    {
        Reads.Enqueue(reference);
        return read(reference, cancellationToken);
    }
    public Task<SecretStoreResult<SecretStoreAvailability>> GetAvailabilityAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(SecretStoreResults.Success(SecretStoreAvailability.Available));
    public Task<SecretStoreOperationResult> SetAsync(SecretReference reference, string secret,
        CancellationToken cancellationToken = default) => throw new AssertionException("Não pode gravar credencial.");
    public Task<SecretStoreOperationResult> DeleteAsync(SecretReference reference,
        CancellationToken cancellationToken = default) => throw new AssertionException("Não pode apagar credencial.");
}
