using System.Text;
using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class AllowSchemaConsent : IAgentSchemaSamplingConsentProvider
{
    public Task<bool> HasLocalConsentAsync(AgentSchemaSamplingRequest request,
        CancellationToken cancellationToken) => Task.FromResult(true);
}
