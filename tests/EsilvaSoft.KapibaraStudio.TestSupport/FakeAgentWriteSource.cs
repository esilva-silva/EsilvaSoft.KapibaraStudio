using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.Testing;


internal sealed class FakeAgentWriteSource : IAgentMongoWriteSource
{
    private int _reads;
    private int _writes;
    private readonly object _gate = new();
    private readonly List<object> _requests = [];

    public int Reads => Volatile.Read(ref _reads);
    public int Writes => Volatile.Read(ref _writes);

    public IReadOnlyList<object> Requests
    {
        get { lock (_gate) return _requests.ToArray(); }
    }

    public AgentMongoWriteSnapshot Snapshot { get; set; } =
        new(true, "{\"_id\":1,\"v\":1}", AgentWriteTestDoubles.StateHash, true, false);

    public Func<CancellationToken, Task<AgentMongoWriteResult>> OnWrite { get; set; } =
        static _ => Task.FromResult(new AgentMongoWriteResult(AgentMongoWriteStatus.Applied, 1, null, true));

    public Task<AgentMongoWriteSnapshot> ReadTargetAsync(ConnectionProfile profile, AgentMongoWriteTarget target,
        CancellationToken cancellationToken)
    {
        Interlocked.Increment(ref _reads);
        lock (_gate) _requests.Add(target);
        return Task.FromResult(Snapshot);
    }

    public Task<AgentMongoWriteResult> InsertOneAsync(ConnectionProfile profile, AgentMongoInsertRequest request,
        CancellationToken cancellationToken) => Write(request, cancellationToken);

    public Task<AgentMongoWriteResult> UpdateOneAsync(ConnectionProfile profile, AgentMongoUpdateRequest request,
        CancellationToken cancellationToken) => Write(request, cancellationToken);

    public Task<AgentMongoWriteResult> DeleteOneAsync(ConnectionProfile profile, AgentMongoDeleteRequest request,
        CancellationToken cancellationToken) => Write(request, cancellationToken);

    public Task<AgentMongoWriteResult> CreateIndexAsync(ConnectionProfile profile, AgentMongoCreateIndexRequest request,
        CancellationToken cancellationToken) => Write(request, cancellationToken);

    public Task<AgentMongoWriteResult> DropIndexAsync(ConnectionProfile profile, AgentMongoDropIndexRequest request,
        CancellationToken cancellationToken) => Write(request, cancellationToken);

    private Task<AgentMongoWriteResult> Write(object request, CancellationToken cancellationToken)
    {
        Interlocked.Increment(ref _writes);
        lock (_gate) _requests.Add(request);
        return OnWrite(cancellationToken);
    }
}
