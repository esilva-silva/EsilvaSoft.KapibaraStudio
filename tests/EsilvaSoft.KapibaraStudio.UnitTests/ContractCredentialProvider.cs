using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class ContractCredentialProvider(string value, CancellationToken expectedToken) : IAgentCredentialProvider
{
    public SecretReference? ObservedReference { get; private set; }
    public CancellationToken ObservedCancellationToken { get; private set; }

    public Task<SecretStoreResult<string>> ResolveAsync(SecretReference reference, CancellationToken cancellationToken = default)
    {
        ObservedReference = reference;
        ObservedCancellationToken = cancellationToken;
        if (cancellationToken != expectedToken)
        {
            throw new InvalidOperationException("Cancellation token was not forwarded.");
        }

        return Task.FromResult(SecretStoreResults.Success(value));
    }
}
