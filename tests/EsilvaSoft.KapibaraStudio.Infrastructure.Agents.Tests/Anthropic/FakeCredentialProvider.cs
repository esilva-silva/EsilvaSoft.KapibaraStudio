using System.Collections.Concurrent;
using System.Net;
using System.Text;
using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Anthropic;

namespace EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Tests.Anthropic;


internal sealed class FakeCredentialProvider : IAgentCredentialProvider
{
    public SecretStoreFailureCode? Failure { get; set; }
    public int Calls => _calls;
    private int _calls;

    public Task<SecretStoreResult<string>> ResolveAsync(SecretReference reference, CancellationToken cancellationToken = default)
    {
        Interlocked.Increment(ref _calls);
        return Task.FromResult(Failure is { } code
            ? SecretStoreResults.Failed<string>(code)
            : SecretStoreResults.Success(ClaudeFixture.SyntheticKey));
    }
}
