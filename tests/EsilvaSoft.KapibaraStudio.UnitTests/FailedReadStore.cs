using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class FailedReadStore(SecretStoreFailureCode failure) : ISecretStore
{
    public List<SecretReference> Reads { get; } = [];
    public int OtherCalls { get; private set; }

    public Task<SecretStoreResult<string>> GetAsync(SecretReference reference, CancellationToken cancellationToken = default)
    {
        Reads.Add(reference);
        return Task.FromResult(SecretStoreResults.Failed<string>(failure));
    }

    public Task<SecretStoreResult<SecretStoreAvailability>> GetAvailabilityAsync(CancellationToken cancellationToken = default)
        => throw UnexpectedCall();

    public Task<SecretStoreOperationResult> SetAsync(SecretReference reference, string secret, CancellationToken cancellationToken = default)
        => throw UnexpectedCall();

    public Task<SecretStoreOperationResult> DeleteAsync(SecretReference reference, CancellationToken cancellationToken = default)
        => throw UnexpectedCall();

    private InvalidOperationException UnexpectedCall()
    {
        OtherCalls++;
        return new InvalidOperationException("A consulta de estado só pode ler a referência do provedor.");
    }
}
