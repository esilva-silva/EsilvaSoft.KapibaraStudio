using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;

internal sealed class AgentRuntimeApprovalState
{
    public AgentRuntimeInteractionState State { get; set; } = AgentRuntimeInteractionState.Announcing;

    /// <summary>Monotonic timestamp (<see cref="System.Diagnostics.Stopwatch"/>), immune to wall-clock changes.</summary>
    public long RequestedAtTimestamp { get; set; }

    /// <summary>Set to 1 by the expiry timer even while a decision is being validated.</summary>
    public int ExpiredFlag;

    public bool Terminal { get; set; }

    /// <summary>Enforced window on the monotonic clock (runtime timeout, or less when the registry expires sooner).</summary>
    public TimeSpan Window { get; init; }

    /// <summary>
    /// Extra delay of the runtime expiry timer. Non-zero when the registry coordinator owns the binding deadline: its
    /// own expiry (audited as expired) cancels the wait first, and the runtime timer is only the backstop.
    /// </summary>
    public TimeSpan TimerGrace { get; init; }

    /// <summary>
    /// Non-null only for an approval requested by the registry through <see cref="AgentRuntimeWriteApprovalBridge"/>:
    /// the verified human decision completes it and is never forwarded to the provider.
    /// </summary>
    public TaskCompletionSource<AgentApprovalOutcome>? RegistryDecision { get; init; }

    public AgentRuntimeWriteCallState? Write { get; init; }
}
