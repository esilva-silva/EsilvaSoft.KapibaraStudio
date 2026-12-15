using System.Net;
using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Infrastructure.Agents.OpenAi;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;

namespace EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Tests.OpenAi;

internal sealed class SwitchableCredentials : IAgentCredentialProvider
{
    private volatile bool _removed;

    public void Remove() => _removed = true;

    public Task<SecretStoreResult<string>> ResolveAsync(
        SecretReference reference, CancellationToken cancellationToken = default) =>
        Task.FromResult(_removed
            ? SecretStoreResults.Failed<string>(SecretStoreFailureCode.NotFound)
            : SecretStoreResults.Success(FakeCredentialProvider.FixtureKey));
}
