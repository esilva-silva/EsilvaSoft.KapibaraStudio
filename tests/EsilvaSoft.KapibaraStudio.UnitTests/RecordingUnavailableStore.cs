using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Infrastructure;
using EsilvaSoft.KapibaraStudio.SystemAdapters;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class RecordingUnavailableStore : ISecretStore
{
    public int ReadCount { get; private set; }
    public SecretReference? LastReference { get; private set; }
    public CancellationToken LastCancellationToken { get; private set; }

    public Task<SecretStoreResult<string>> GetAsync(SecretReference reference, CancellationToken cancellationToken = default)
    {
        ReadCount++;
        LastReference = reference;
        LastCancellationToken = cancellationToken;
        return Task.FromResult(SecretStoreResults.Failed<string>(SecretStoreFailureCode.Unavailable));
    }

    public Task<SecretStoreResult<SecretStoreAvailability>> GetAvailabilityAsync(CancellationToken cancellationToken = default) =>
        throw new AssertionException("A composição não deve consultar o backend.");

    public Task<SecretStoreOperationResult> SetAsync(SecretReference reference, string secret, CancellationToken cancellationToken = default) =>
        throw new AssertionException("A resolução não deve escrever segredos.");

    public Task<SecretStoreOperationResult> DeleteAsync(SecretReference reference, CancellationToken cancellationToken = default) =>
        throw new AssertionException("A resolução não deve excluir segredos.");
}
