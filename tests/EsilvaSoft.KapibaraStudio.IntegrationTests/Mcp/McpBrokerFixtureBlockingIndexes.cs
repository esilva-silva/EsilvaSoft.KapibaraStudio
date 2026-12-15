using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests.Mcp;

/// <summary>Counts every dispatch; optionally blocks until cancelled to observe isolation and no replay.</summary>
internal sealed class McpBrokerFixtureBlockingIndexes : IAgentMongoIndexSource
{
    private int _calls;
    private int _cancelled;
    public int Calls => Volatile.Read(ref _calls);
    public int Cancelled => Volatile.Read(ref _cancelled);
    public volatile bool Block;
    public TaskCompletionSource Started { get; private set; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public async Task<AgentMongoIndexPage> GetIndexesAsync(ConnectionProfile profile, string database, string collection,
        TimeSpan maximumExecutionTime, CancellationToken cancellationToken)
    {
        Interlocked.Increment(ref _calls);
        Started.TrySetResult();
        if (Block)
        {
            try { await Task.Delay(Timeout.Infinite, cancellationToken); }
            catch (OperationCanceledException)
            {
                Interlocked.Increment(ref _cancelled);
                throw;
            }
        }
        return new AgentMongoIndexPage([new("ttl_big", ["createdAt"], false, false, false) { TtlSeconds = 9007199254740993L }], false, true);
    }

    public void ResetStarted() => Started = new(TaskCreationOptions.RunContinuationsAsynchronously);
}
