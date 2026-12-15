using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.LocalAi.Core;


/// <summary>Result of choosing an agent profile for the current GPU budget and available memory.</summary>
public sealed record AgentProfileSelection
{
    public DewExecution? DewRoute { get; init; }
    public AgentModelProfile? Profile { get; init; }
    /// <summary>Generator window to use: the profile's <c>max_length</c>, or a reduced one.</summary>
    public int ContextTokens { get; init; }
    public AgentProfileUnavailableReason UnavailableReason { get; init; }
    /// <summary>The user chose the profile; the selector only warns when it does not fit.</summary>
    public bool IsOverride { get; init; }
    /// <summary>Estimate plus margin fits the budget and the available memory.</summary>
    public bool FitsBudget { get; init; }
    /// <summary>A lower profile than the largest installed one, because a larger one did not fit or failed.</summary>
    public bool Downgraded { get; init; }
    /// <summary>Number of fallback steps already taken after load or generation failures.</summary>
    public int FailureSteps { get; init; }
    public GpuMemoryBudget? Budget { get; init; }
    public long? AvailableRamBytes { get; init; }

    public bool IsAvailable => Profile is not null;
    public bool ReducedContext => Profile is { } profile && ContextTokens < profile.MaxLength;

    public static AgentProfileSelection Unavailable(AgentProfileUnavailableReason reason, GpuMemoryBudget? budget = null, long? ram = null) =>
        new() { UnavailableReason = reason, Budget = budget, AvailableRamBytes = ram };
}
