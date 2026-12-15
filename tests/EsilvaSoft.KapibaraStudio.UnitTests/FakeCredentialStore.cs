using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents.Broker;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Infrastructure;
using EsilvaSoft.KapibaraStudio.SystemAdapters;
using System.Text;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class FakeCredentialStore : IClientTransportCredentialStore
{
    public Task<string?> ReadAsync(SecretReference reference, CancellationToken cancellationToken) =>
        throw new AssertionException("A composition check must not read a credential.");
}
