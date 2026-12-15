using System.Text;
using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class StubIndexSource : IAgentMongoIndexSource
{
    public AgentMongoIndexPage Page { get; init; } = new([], false, true);
    public Func<CancellationToken, Task<AgentMongoIndexPage>>? Handler { get; init; }
    public int Calls { get; private set; }
    public TimeSpan? MaximumExecutionTime { get; private set; }
    public Task<AgentMongoIndexPage> GetIndexesAsync(ConnectionProfile profile, string database,
        string collection, TimeSpan maximumExecutionTime, CancellationToken cancellationToken)
    {
        Calls++;
        MaximumExecutionTime = maximumExecutionTime;
        return Handler is null ? Task.FromResult(Page) : Handler(cancellationToken);
    }
}
