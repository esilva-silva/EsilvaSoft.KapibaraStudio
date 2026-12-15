using System.ClientModel.Primitives;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Infrastructure.Agents.OpenAi;

namespace EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Tests.OpenAi;


internal sealed class FakeCredentialProvider(SecretStoreResult<string> result) : IAgentCredentialProvider
{
    public const string FixtureKey = "fixture-placeholder-not-a-credential";

    public int Calls { get; private set; }

    public static FakeCredentialProvider WithKey(string key = FixtureKey) => new(SecretStoreResults.Success(key));

    public static FakeCredentialProvider Failing(SecretStoreFailureCode code) => new(SecretStoreResults.Failed<string>(code));

    public Task<SecretStoreResult<string>> ResolveAsync(SecretReference reference, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Calls++;
        return Task.FromResult(result);
    }
}
