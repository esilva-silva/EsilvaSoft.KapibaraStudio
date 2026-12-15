using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;

/// <summary>Lock order is always session gate, then turn gate, then the queue's private lock.</summary>
internal sealed class AgentRuntimeSessionState(
    IAgentSession providerSession, string providerId, AgentOutputDestination outputDestination, int maxConcurrentTools)
{
    private long _sequence;

    public object Gate { get; } = new();

    public IAgentSession ProviderSession { get; } = providerSession;

    public string ProviderId { get; } = providerId;

    /// <summary>Destination derived from the provider declaration; bindings must match it exactly.</summary>
    public AgentOutputDestination OutputDestination { get; } = outputDestination;

    public CancellationTokenSource Lifetime { get; } = new();

    public SemaphoreSlim ToolSlots { get; } = new(maxConcurrentTools, maxConcurrentTools);

    public HashSet<AgentTurnId> TurnIds { get; } = [];

    public AgentRuntimeTurnState? ActiveTurn { get; set; }

    /// <summary>The single registry write of this session in flight (lote 10); guarded by <see cref="Gate"/>.</summary>
    public AgentRuntimeWriteCallState? ActiveWrite { get; set; }

    public Task TurnDrained { get; set; } = Task.CompletedTask;

    public Task? LifetimeCancellationTask { get; set; }

    public Task? ProviderCancelTask { get; set; }

    public Task<bool>? InterruptTask { get; set; }

    public Task<bool>? ShutdownTask { get; set; }

    public bool Closed { get; set; }

    /// <summary>
    /// Provider-native tool names this session may report as display-only observations, snapshotted and sanitized
    /// when the session starts (never re-read from the adapter).
    /// </summary>
    public HashSet<string> ObservableNativeTools { get; init; } = new HashSet<string>(StringComparer.Ordinal);

    /// <summary>Typed adapter error codes forwarded as-is (sanitized snapshot taken when the session starts).</summary>
    public HashSet<string> ProviderErrorCodes { get; init; } = new HashSet<string>(StringComparer.Ordinal);

    /// <summary>Snapshot of the local provider's proven capability; never inferred from an event.</summary>
    public bool SupportsReasoning { get; init; }

    public long NextSequence() => Interlocked.Increment(ref _sequence);
}
