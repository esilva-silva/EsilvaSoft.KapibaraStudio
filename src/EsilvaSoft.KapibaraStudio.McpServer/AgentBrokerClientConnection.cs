using System.Collections.Concurrent;
using EsilvaSoft.KapibaraStudio.Application.Agents.Broker;

namespace EsilvaSoft.KapibaraStudio.McpServer;

internal sealed class AgentBrokerClientConnection(Stream stream)
{
    private int _dead;
    public Stream Stream { get; } = stream;
    public ConcurrentDictionary<long, TaskCompletionSource<AgentBrokerMessage>> Pending { get; } = new();
    public Task? Reader { get; set; }
    public bool IsAlive => Volatile.Read(ref _dead) == 0;
    public bool MarkDead() => Interlocked.Exchange(ref _dead, 1) == 0;
}
