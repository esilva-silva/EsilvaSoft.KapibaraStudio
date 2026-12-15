using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Infrastructure.Agents.OpenAi;
using NUnit.Framework;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests.OpenAi;

internal sealed class EnvironmentCredential(string key) : IAgentCredentialProvider
{
    public Task<SecretStoreResult<string>> ResolveAsync(SecretReference reference, CancellationToken cancellationToken = default) =>
        Task.FromResult(SecretStoreResults.Success(key));
}
