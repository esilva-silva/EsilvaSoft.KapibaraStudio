using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Infrastructure;
using LiteDB;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests;

internal sealed class FakeStore : ISecretStore
{
    public Dictionary<SecretReference, string> Values { get; } = [];
    public bool FailReadOnce { get; set; }
    public bool FailDeleteOnce { get; set; }
    public Func<Task>? AfterSetAsync { get; set; }
    public Func<Task>? BeforeDeleteAsync { get; set; }

    public Task<SecretStoreResult<SecretStoreAvailability>> GetAvailabilityAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(SecretStoreResults.Success(SecretStoreAvailability.Available));

    public Task<SecretStoreResult<string>> GetAsync(SecretReference reference, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (FailReadOnce)
        {
            FailReadOnce = false;
            return Task.FromResult(SecretStoreResults.Failed<string>(SecretStoreFailureCode.Unavailable));
        }
        return Task.FromResult(Values.TryGetValue(reference, out var value)
            ? SecretStoreResults.Success(value) : SecretStoreResults.Failed<string>(SecretStoreFailureCode.NotFound));
    }

    public async Task<SecretStoreOperationResult> SetAsync(SecretReference reference, string secret,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Values[reference] = secret;
        if (AfterSetAsync is { } callback) await callback();
        return SecretStoreOperationResult.Success();
    }

    public async Task<SecretStoreOperationResult> DeleteAsync(SecretReference reference, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (BeforeDeleteAsync is { } callback) await callback();
        if (FailDeleteOnce)
        {
            FailDeleteOnce = false;
            return SecretStoreOperationResult.Failed(SecretStoreFailureCode.Unavailable);
        }
        return Values.Remove(reference) ? SecretStoreOperationResult.Success()
            : SecretStoreOperationResult.Failed(SecretStoreFailureCode.NotFound);
    }
}
