namespace EsilvaSoft.KapibaraStudio.Application.Agents;

internal sealed class AgentToolInvocationLease : IDisposable
{
    private AgentToolInvocationQuota? _owner;
    private readonly Guid _sessionId;
    private readonly Guid? _connectionId;
    private int _references = 1;
    private int _disposed;

    internal AgentToolInvocationLease(AgentToolInvocationQuota owner, Guid sessionId, Guid? connectionId)
    {
        _owner = owner;
        _sessionId = sessionId;
        _connectionId = connectionId;
    }

    // A source that ignores cancellation still occupies its slot until its task finishes.
    public void HoldUntil(Task operation)
    {
        if (operation.IsCompleted)
        {
            _ = operation.Exception;
            return;
        }
        Interlocked.Increment(ref _references);
        _ = operation.ContinueWith(completed =>
        {
            _ = completed.Exception;
            ReleaseReference();
        }, CancellationToken.None, TaskContinuationOptions.ExecuteSynchronously,
            TaskScheduler.Default);
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) == 0) ReleaseReference();
    }

    private void ReleaseReference()
    {
        if (Interlocked.Decrement(ref _references) == 0)
            Interlocked.Exchange(ref _owner, null)?.Leave(_sessionId, _connectionId);
    }
}
