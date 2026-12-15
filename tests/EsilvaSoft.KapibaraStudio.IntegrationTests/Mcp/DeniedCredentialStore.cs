using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Infrastructure;
using EsilvaSoft.KapibaraStudio.Infrastructure.LocalAi;
using Microsoft.Extensions.DependencyInjection;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests.Mcp;

internal sealed class DeniedCredentialStore : ISecretStore
{
    public List<SecretReference> Reads { get; } = [];
    public bool DenyReads { get; set; } = true;
    public Task<SecretStoreResult<SecretStoreAvailability>> GetAvailabilityAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(SecretStoreResults.Success(SecretStoreAvailability.Available));
    public Task<SecretStoreResult<string>> GetAsync(SecretReference reference, CancellationToken cancellationToken = default)
    {
        Reads.Add(reference);
        return Task.FromResult(DenyReads ? SecretStoreResults.Failed<string>(SecretStoreFailureCode.Denied)
            : SecretStoreResults.Success("mongodb://reader:synthetic-password-canary@synthetic.invalid/app"));
    }
    public Task<SecretStoreOperationResult> SetAsync(SecretReference reference, string secret,
        CancellationToken cancellationToken = default) => throw new AssertionException("Não pode gravar credencial.");
    public Task<SecretStoreOperationResult> DeleteAsync(SecretReference reference,
        CancellationToken cancellationToken = default) => throw new AssertionException("Não pode apagar credencial.");
}
