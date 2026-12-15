using System.Text;
using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Infrastructure;
using MongoDB.Bson;
using MongoDB.Driver;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests;

// Local consent is trusted host state; this stub grants exactly one namespace and records every request.
internal sealed class ConsoleMongoExactSchemaConsent(Guid connectionId, string database, string collection)
    : IAgentSchemaSamplingConsentProvider
{
    private int _calls;
    public int Calls => Volatile.Read(ref _calls);

    public Task<bool> HasLocalConsentAsync(AgentSchemaSamplingRequest request, CancellationToken cancellationToken)
    {
        Interlocked.Increment(ref _calls);
        return Task.FromResult(request.ConnectionId == connectionId &&
            string.Equals(request.Database, database, StringComparison.Ordinal) &&
            string.Equals(request.Collection, collection, StringComparison.Ordinal));
    }
}
