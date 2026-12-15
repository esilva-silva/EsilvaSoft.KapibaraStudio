using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

/// <summary>Vault double that fails every call with <paramref name="code"/>, or throws with a canary when null.</summary>
internal sealed class FailingSecretStore(SecretStoreFailureCode? code) : ISecretStore
{
    public Task<SecretStoreResult<SecretStoreAvailability>> GetAvailabilityAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(SecretStoreResults.Success(SecretStoreAvailability.Available));

    public Task<SecretStoreResult<string>> GetAsync(SecretReference reference, CancellationToken cancellationToken = default) =>
        code is { } failure ? Task.FromResult(SecretStoreResults.Failed<string>(failure)) : throw new IOException("sk-canary");

    public Task<SecretStoreOperationResult> SetAsync(SecretReference reference, string secret,
        CancellationToken cancellationToken = default) =>
        code is { } failure ? Task.FromResult(SecretStoreOperationResult.Failed(failure)) : throw new IOException("sk-canary");

    public Task<SecretStoreOperationResult> DeleteAsync(SecretReference reference, CancellationToken cancellationToken = default) =>
        code is { } failure ? Task.FromResult(SecretStoreOperationResult.Failed(failure)) : throw new IOException("sk-canary");
}
