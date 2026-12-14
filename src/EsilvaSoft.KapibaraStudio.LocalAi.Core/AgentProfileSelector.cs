using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.LocalAi.Core;

/// <summary>Why no agent profile can be used.</summary>
public enum AgentProfileUnavailableReason
{
    None,
    /// <summary>No DirectML device or budget (Linux, no compatible GPU, DXGI failure). There is no CPU alternative.</summary>
    DirectMlUnavailable,
    /// <summary>No package of a published agent profile is installed.</summary>
    NoProfileInstalled,
    /// <summary>The manually chosen profile is not installed.</summary>
    OverrideNotInstalled,
    /// <summary>No installed profile fits the GPU budget and the available memory, even with a reduced context.</summary>
    InsufficientMemory,
}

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

/// <summary>
/// Chooses the local agent DirectML profile (plan B3). Automatic: the largest installed, non-experimental profile whose
/// estimate plus margin fits the current GPU budget and whose RAM floor fits the available memory; a profile first tries
/// smaller windows (down to its minimum context) before a lower profile is considered. A manual choice is honoured
/// with a warning when it does not fit. After a failure the chain is: reduce context, then a lower profile, then
/// disable the agent with a message. Only Dew 1.2 supports a CPU route.
/// </summary>
public static class AgentProfileSelector
{
    public static AgentProfileSelection SelectDew(AgentModelProfile profile, IReadOnlyList<GpuMemoryBudget> devices,
        long? ram, string preference, AgentProfileSelection? previous = null, bool overflow = false)
    {
        ArgumentNullException.ThrowIfNull(profile);
        ArgumentNullException.ThrowIfNull(devices);
        ArgumentNullException.ThrowIfNull(preference);
        if (overflow && previous is null) throw new ArgumentException("A janela anterior é obrigatória.", nameof(previous));
        var automatic = preference.Length == 0;
        var failed = previous?.DewRoute;
        var reason = failed is null ? null : overflow ? "dewContext" : "dewFailure";
        var steps = previous is null ? 0 : previous.FailureSteps + 1;
        AgentProfileSelection Selected(string key, string name, int context, GpuMemoryBudget? budget) => new()
        {
            Profile = profile, ContextTokens = context, FitsBudget = true, Budget = budget, AvailableRamBytes = ram,
            DewRoute = new(key, name, context, reason), FailureSteps = steps, Downgraded = reason is not null
        };
        var unavailable = AgentProfileSelection.Unavailable(AgentProfileUnavailableReason.InsufficientMemory, ram: ram);
        if (ram < profile.MinimumRamBytes || failed?.IsCpu == true) return unavailable;
        var ordered = devices.Where(g => g.DeviceKey is not null && (automatic || preference == g.DeviceKey))
            .OrderBy(g => g.IsIntegrated).ThenByDescending(g => g.DedicatedBytes).ToArray();
        if (!automatic && preference != "cpu" && ordered.Length == 0)
            return AgentProfileSelection.Unavailable(AgentProfileUnavailableReason.DirectMlUnavailable, ram: ram);
        var minimum = overflow ? previous!.ContextTokens + 1 : profile.MinimumContextTokens;
        var start = failed is null ? 0 : Array.FindIndex(ordered, g => g.DeviceKey == failed.Key);
        if (start < 0) start = ordered.Length;
        for (var index = start; index < ordered.Length; index++)
        {
            var gpu = ordered[index];
            var limit = gpu.IsIntegrated ? 2048 : gpu.DedicatedBytes <= 2L * 1024 * 1024 * 1024 ? 1024 : 4096;
            if (failed is not null && failed.Key == gpu.DeviceKey) limit = overflow ? 0 : failed.ContextTokens / 2;
            for (var size = Math.Min(limit, profile.MaxLength); size >= minimum; size /= 2)
            {
                var required = profile.EstimatedVramBytes(size) + profile.MarginBytes;
                if (required > gpu.AvailableBytes || (gpu.IsIntegrated && (ram is null || ram < required + profile.MinimumRamBytes))) continue;
                if (size < Math.Min(limit, profile.MaxLength)) reason ??= "dewMemory";
                return Selected(gpu.DeviceKey!, gpu.AdapterName, size, gpu);
            }
            reason ??= "dewMemory";
        }
        if ((!automatic && preference != "cpu") || profile.MaxLength < minimum) return unavailable;
        if (automatic && ordered.Length == 0) reason ??= "dewNoGpu";
        return Selected("cpu", "CPU", Math.Min(4096, profile.MaxLength), null);
    }

    public static AgentProfileSelection Select(IReadOnlyCollection<AgentModelProfile> installed, GpuBudgetResult budget, long? availableRamBytes,
        string? overrideId = null)
    {
        ArgumentNullException.ThrowIfNull(installed);
        ArgumentNullException.ThrowIfNull(budget);
        if (budget.Budget is not { } gpu) return AgentProfileSelection.Unavailable(AgentProfileUnavailableReason.DirectMlUnavailable, ram: availableRamBytes);
        if (AgentModelProfiles.FindById(overrideId) is { } catalogEntry)
        {
            if (Installed(installed, catalogEntry) is not { } chosen)
                return AgentProfileSelection.Unavailable(AgentProfileUnavailableReason.OverrideNotInstalled, gpu, availableRamBytes);
            var context = LargestFittingContext(chosen, chosen.MaxLength, gpu, availableRamBytes);
            return new()
            {
                Profile = chosen, ContextTokens = context ?? chosen.MaxLength, IsOverride = true, FitsBudget = context is not null,
                Budget = gpu, AvailableRamBytes = availableRamBytes,
            };
        }
        var candidates = Automatic(installed);
        if (candidates.Count == 0) return AgentProfileSelection.Unavailable(AgentProfileUnavailableReason.NoProfileInstalled, gpu, availableRamBytes);
        return FirstFitting(candidates, gpu, availableRamBytes, downgradedFrom: null, failureSteps: 0);
    }

    /// <summary>
    /// The next selection after <paramref name="failed"/> could not load or generate: half the context while the profile
    /// still serves it, otherwise the next lower installed profile that fits; when none remains, the agent is disabled.
    /// </summary>
    public static AgentProfileSelection NextAfterFailure(AgentProfileSelection failed, IReadOnlyCollection<AgentModelProfile> installed,
        GpuBudgetResult budget, long? availableRamBytes)
    {
        ArgumentNullException.ThrowIfNull(failed);
        ArgumentNullException.ThrowIfNull(installed);
        ArgumentNullException.ThrowIfNull(budget);
        if (failed.Profile is not { } profile) return failed;
        var steps = failed.FailureSteps + 1;
        if (budget.Budget is not { } gpu)
            return AgentProfileSelection.Unavailable(AgentProfileUnavailableReason.DirectMlUnavailable, ram: availableRamBytes) with { FailureSteps = steps };
        var reduced = failed.ContextTokens / 2;
        if (reduced >= profile.MinimumContextTokens)
            return failed with { ContextTokens = reduced, FitsBudget = Fits(profile, reduced, gpu, availableRamBytes), FailureSteps = steps, Budget = gpu, AvailableRamBytes = availableRamBytes };
        var lower = Automatic(installed).Where(candidate => Rank(candidate) < Rank(profile)).ToArray();
        if (lower.Length == 0)
            return AgentProfileSelection.Unavailable(AgentProfileUnavailableReason.InsufficientMemory, gpu, availableRamBytes) with { FailureSteps = steps };
        return FirstFitting(lower, gpu, availableRamBytes, downgradedFrom: profile, failureSteps: steps);
    }

    /// <summary>Estimate of the window plus the profile margin fits the GPU budget, and the RAM floor fits when known.</summary>
    public static bool Fits(AgentModelProfile profile, int contextTokens, GpuMemoryBudget budget, long? availableRamBytes)
    {
        ArgumentNullException.ThrowIfNull(profile);
        ArgumentNullException.ThrowIfNull(budget);
        return profile.EstimatedVramBytes(contextTokens) + profile.MarginBytes <= budget.AvailableBytes
            && (availableRamBytes is not { } ram || ram >= profile.MinimumRamBytes);
    }

    private static AgentProfileSelection FirstFitting(IReadOnlyList<AgentModelProfile> candidates, GpuMemoryBudget gpu, long? ram,
        AgentModelProfile? downgradedFrom, int failureSteps)
    {
        for (var index = 0; index < candidates.Count; index++)
        {
            var profile = candidates[index];
            if (LargestFittingContext(profile, profile.MaxLength, gpu, ram) is not { } context) continue;
            return new()
            {
                Profile = profile, ContextTokens = context, FitsBudget = true, Downgraded = index > 0 || downgradedFrom is not null,
                FailureSteps = failureSteps, Budget = gpu, AvailableRamBytes = ram,
            };
        }
        return AgentProfileSelection.Unavailable(AgentProfileUnavailableReason.InsufficientMemory, gpu, ram) with { FailureSteps = failureSteps };
    }

    /// <summary>Halves the window from <paramref name="start"/> down to the profile minimum until it fits.</summary>
    private static int? LargestFittingContext(AgentModelProfile profile, int start, GpuMemoryBudget gpu, long? ram)
    {
        for (var context = start; context >= profile.MinimumContextTokens; context /= 2)
            if (Fits(profile, context, gpu, ram)) return context;
        return null;
    }

    /// <summary>
    /// Installed, non-experimental profiles from the largest to the smallest. Installed entries carry their package's
    /// limits and folder, so they are matched to the catalog by id.
    /// </summary>
    private static List<AgentModelProfile> Automatic(IReadOnlyCollection<AgentModelProfile> installed) =>
        AgentModelProfiles.All.Reverse().Where(profile => !profile.IsExperimental
                && (profile.Id != AgentModelProfiles.StandardFp16.Id || installed.All(item => item.Id == profile.Id || item.IsExperimental)))
            .Select(profile => Installed(installed, profile)).OfType<AgentModelProfile>().ToList();

    private static AgentModelProfile? Installed(IReadOnlyCollection<AgentModelProfile> installed, AgentModelProfile catalogEntry) =>
        installed.FirstOrDefault(profile => string.Equals(profile.Id, catalogEntry.Id, StringComparison.Ordinal));

    private static int Rank(AgentModelProfile profile)
    {
        for (var index = 0; index < AgentModelProfiles.All.Count; index++)
            if (string.Equals(AgentModelProfiles.All[index].Id, profile.Id, StringComparison.Ordinal)) return index;
        return -1;
    }
}
