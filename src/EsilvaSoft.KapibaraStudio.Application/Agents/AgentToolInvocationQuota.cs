namespace EsilvaSoft.KapibaraStudio.Application.Agents;

/// <summary>Process-local admission control owned by the single tool registry instance.</summary>
internal sealed class AgentToolInvocationQuota
{
    internal const int MaximumPerSession = 2;
    internal const int MaximumPerConnection = 4;
    internal const int MaximumGlobal = 8;
    internal const int LegacyMaximumPerTurn = 20;
    private const int MaximumTrackedTurns = 4_096;
    private static readonly TimeSpan TurnIdleLifetime = TimeSpan.FromHours(1);

    private readonly object _gate = new();
    private readonly Dictionary<Guid, int> _sessions = [];
    private readonly Dictionary<Guid, int> _connections = [];
    private readonly Dictionary<(Guid SessionId, Guid TurnId), TurnUsage> _turns = [];
    private int _global;

    public AgentToolInvocationLease? TryEnter(Guid sessionId, Guid turnId, Guid? connectionId) =>
        TryEnter(sessionId, turnId, connectionId, trackTurn: true, out _);

    /// <summary>
    /// Admits one call. <paramref name="trackTurn"/> is <see langword="false"/> only for ingresses without a real
    /// model turn (MCP): each call carries a fresh correlation id there, so tracking it would never bound anything and
    /// would only fill the shared turn table until every new turn, chat included, is refused. On refusal, <c>busy</c>
    /// is <see langword="true"/> for transient concurrency saturation (session, connection or global slots) and
    /// <see langword="false"/> for an exhausted turn budget, which a retry within the same turn cannot fix.
    /// The first admission captures <paramref name="maximumPerTurn"/> for that turn; null removes its total-call
    /// limit while concurrency, table capacity and late-operation lease tracking remain active.
    /// </summary>
    public AgentToolInvocationLease? TryEnter(Guid sessionId, Guid turnId, Guid? connectionId, bool trackTurn, out bool busy,
        int? maximumPerTurn = LegacyMaximumPerTurn)
    {
        busy = false;
        if (maximumPerTurn is <= 0) throw new ArgumentOutOfRangeException(nameof(maximumPerTurn));
        if (sessionId == Guid.Empty || turnId == Guid.Empty)
            throw new ArgumentException("A session and turn are required for quota admission.");
        lock (_gate)
        {
            if (trackTurn)
            {
                var now = DateTimeOffset.UtcNow;
                PruneIdleTurns(now);
                var turnKey = (sessionId, turnId);
                if (!_turns.TryGetValue(turnKey, out var usage))
                {
                    // If all slots still belong to live turns, deny new turns instead of evicting
                    // their counters and silently granting a fresh call budget.
                    if (_turns.Count >= MaximumTrackedTurns) return null;
                    usage = new TurnUsage(0, now, maximumPerTurn);
                }
                if (usage.MaximumCalls is { } maximum && usage.Count >= maximum) return null;
                _turns[turnKey] = usage with { Count = usage.Count + 1, LastSeenUtc = now };
            }

            if (_global >= MaximumGlobal ||
                _sessions.GetValueOrDefault(sessionId) >= MaximumPerSession ||
                connectionId is { } id && _connections.GetValueOrDefault(id) >= MaximumPerConnection)
            {
                busy = true;
                return null;
            }

            _global++;
            _sessions[sessionId] = _sessions.GetValueOrDefault(sessionId) + 1;
            if (connectionId is { } connection)
                _connections[connection] = _connections.GetValueOrDefault(connection) + 1;
            return new AgentToolInvocationLease(this, sessionId, connectionId);
        }
    }

    internal void Leave(Guid sessionId, Guid? connectionId)
    {
        lock (_gate)
        {
            _global--;
            Decrement(_sessions, sessionId);
            if (connectionId is { } connection) Decrement(_connections, connection);
        }
    }

    private static void Decrement(Dictionary<Guid, int> counters, Guid key)
    {
        var remaining = counters[key] - 1;
        if (remaining == 0) counters.Remove(key);
        else counters[key] = remaining;
    }

    private void PruneIdleTurns(DateTimeOffset now)
    {
        foreach (var key in _turns.Where(item => now - item.Value.LastSeenUtc > TurnIdleLifetime)
                     .Select(item => item.Key).ToArray())
            _turns.Remove(key);
    }
}
