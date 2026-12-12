namespace EsilvaSoft.KapibaraStudio.LocalAi.Core;

/// <summary>Size class of a local agent package published for DirectML. Larger values serve more of the agent.</summary>
public enum AgentModelProfileTier
{
    Nano = 0,
    Lite = 1,
    Standard = 2,
}

/// <summary>Reasoning a profile allows: none, a short switchable budget, or the package's full protocol.</summary>
public enum AgentProfileReasoning
{
    /// <summary>Never reasons; the turn always sends the package's disabled-generation suffix.</summary>
    None,
    /// <summary>Reasoning can be switched off; when on, each generation is capped at <see cref="AgentModelProfile.ReasoningBudgetTokens"/>.</summary>
    ShortSwitchable,
    /// <summary>The package metadata governs reasoning (toggle and budget) without an extra profile cap.</summary>
    PackageDefined,
}

/// <summary>
/// One DirectML variant of the local agent (plan "Agent DirectML", Parte B): where it is published, what it needs from
/// the GPU and the limits the runtime applies to every turn. A profile without a pinned 40-hex revision is not published
/// yet: it is never listed for download nor chosen automatically.
/// </summary>
/// <remarks>
/// Memory figures are planning estimates (weights + KV of <see cref="MaxLength"/> tokens in FP16) until the model
/// repository measures each package on hardware (A6); they are a floor for the selector, not a homologation.
/// </remarks>
public sealed record AgentModelProfile
{
    private const long MiB = 1024L * 1024;
    private const long GiB = 1024L * MiB;

    /// <summary>Stable identifier persisted in preferences, such as <c>nano</c> or <c>standard-fp16</c>.</summary>
    public required string Id { get; init; }
    public required AgentModelProfileTier Tier { get; init; }
    /// <summary>Product name shown to the user (Nano, Lite, Standard, Standard INT4).</summary>
    public required string DisplayName { get; init; }
    public required string Repository { get; init; }
    public required string Folder { get; init; }
    public required string Tag { get; init; }
    /// <summary>Immutable hub commit of <see cref="Tag"/>; null until the package is published.</summary>
    public string? Revision { get; init; }
    /// <summary>Experimental variants are never chosen automatically; a manual choice shows a warning.</summary>
    public bool IsExperimental { get; init; }
    /// <summary>GPU memory used by weights, runtime buffers and allocator overhead, without the KV cache.</summary>
    public required long WeightsVramBytes { get; init; }
    /// <summary>KV cache cost of one token of context (FP16 keys and values over every layer).</summary>
    public required long KvBytesPerToken { get; init; }
    /// <summary>Free budget kept beyond the estimate: 0.4/1/2 GiB for Nano/Lite/Standard.</summary>
    public required long MarginBytes { get; init; }
    /// <summary>Available physical memory the process needs besides the GPU, for tokenizer, host buffers and paging.</summary>
    public required long MinimumRamBytes { get; init; }
    /// <summary>Generator window (<c>max_length</c>): prompt plus new tokens, set before the generator is created.</summary>
    public required int MaxLength { get; init; }
    /// <summary>Smallest window the profile still serves; below it the selector moves to a lower profile.</summary>
    public required int MinimumContextTokens { get; init; }
    /// <summary>Ceiling of new tokens in one generation step, reasoning included.</summary>
    public required int MaxNewTokens { get; init; }
    public required int MaxToolCallsPerTurn { get; init; }
    public required int MaxToolResultBytes { get; init; }
    /// <summary>Context declared for the package; equal to <see cref="MaxLength"/> until hardware evidence says otherwise.</summary>
    public required int HomologatedContextTokens { get; init; }
    public required AgentProfileReasoning Reasoning { get; init; }
    /// <summary>Per-generation reasoning cap for <see cref="AgentProfileReasoning.ShortSwitchable"/>; zero otherwise.</summary>
    public int ReasoningBudgetTokens { get; init; }

    /// <summary>Published at a pinned 40-hex commit; only published profiles are listed or selected.</summary>
    public bool IsPublished => AgentModelPublications.IsPinnedRevision(Revision);

    /// <summary>Folder the download installs into: repository name, a dash and the variant folder.</summary>
    public string InstallFolderName => Repository[(Repository.IndexOf('/') + 1)..] + "-" + Folder;

    /// <summary>Estimated GPU memory for a window of <paramref name="contextTokens"/>, without the margin.</summary>
    public long EstimatedVramBytes(int contextTokens) => WeightsVramBytes + KvBytesPerToken * Math.Max(0, contextTokens);

    /// <summary>Estimated GPU memory at the full window of the profile, without the margin.</summary>
    public long MinimumVramBytes => EstimatedVramBytes(MaxLength);

    internal static long Gib(double value) => (long)(value * GiB);
    internal static long Mib(double value) => (long)(value * MiB);
}

/// <summary>
/// Catalog of the local agent DirectML profiles, from the smallest to the largest. Standard FP16 is the published
/// agent-v2 package (<see cref="AgentModelPublications"/>); the others wait for their pinned revisions.
/// </summary>
public static class AgentModelProfiles
{
    // KV per token: 2 (K and V) × layers × KV heads × head dim × 2 bytes (FP16). Qwen3-0.6B/1.7B: 28 × 8 × 128;
    // Qwen3-4B: 36 × 8 × 128.
    private const long QwenSmallKvBytesPerToken = 2L * 28 * 8 * 128 * 2;
    private const long Qwen4BKvBytesPerToken = 2L * 36 * 8 * 128 * 2;

    public static AgentModelProfile Nano { get; } = new()
    {
        Id = "nano", Tier = AgentModelProfileTier.Nano, DisplayName = "Nano",
        Repository = AgentModelPublications.NanoRepository, Folder = AgentModelPublications.NanoFolder,
        Tag = AgentModelPublications.NanoTag, Revision = AgentModelPublications.NanoRevision,
        WeightsVramBytes = AgentModelProfile.Gib(0.9), KvBytesPerToken = QwenSmallKvBytesPerToken,
        MarginBytes = AgentModelProfile.Gib(0.4), MinimumRamBytes = AgentModelProfile.Gib(1.2),
        MaxLength = 1024, MinimumContextTokens = 512, MaxNewTokens = 192, MaxToolCallsPerTurn = 2, MaxToolResultBytes = 768,
        HomologatedContextTokens = 1024, Reasoning = AgentProfileReasoning.None,
    };

    public static AgentModelProfile Lite { get; } = new()
    {
        Id = "lite", Tier = AgentModelProfileTier.Lite, DisplayName = "Lite",
        Repository = AgentModelPublications.LiteRepository, Folder = AgentModelPublications.LiteFolder,
        Tag = AgentModelPublications.LiteTag, Revision = AgentModelPublications.LiteRevision,
        WeightsVramBytes = AgentModelProfile.Gib(2.5), KvBytesPerToken = QwenSmallKvBytesPerToken,
        MarginBytes = AgentModelProfile.Gib(1), MinimumRamBytes = AgentModelProfile.Gib(2.5),
        MaxLength = 4096, MinimumContextTokens = 2048, MaxNewTokens = 512, MaxToolCallsPerTurn = 4, MaxToolResultBytes = 2048,
        HomologatedContextTokens = 4096, Reasoning = AgentProfileReasoning.ShortSwitchable, ReasoningBudgetTokens = 256,
    };

    public static AgentModelProfile StandardInt4 { get; } = new()
    {
        Id = "standard-int4", Tier = AgentModelProfileTier.Standard, DisplayName = "Standard INT4", IsExperimental = true,
        Repository = AgentModelPublications.Repository, Folder = AgentModelPublications.StandardInt4Folder,
        Tag = AgentModelPublications.StandardInt4Tag, Revision = AgentModelPublications.StandardInt4Revision,
        WeightsVramBytes = AgentModelProfile.Gib(3.5), KvBytesPerToken = Qwen4BKvBytesPerToken,
        MarginBytes = AgentModelProfile.Gib(2), MinimumRamBytes = AgentModelProfile.Gib(4),
        MaxLength = 8192, MinimumContextTokens = 4096, MaxNewTokens = 1024, MaxToolCallsPerTurn = 12, MaxToolResultBytes = 6144,
        HomologatedContextTokens = 8192, Reasoning = AgentProfileReasoning.PackageDefined,
    };

    public static AgentModelProfile StandardFp16 { get; } = new()
    {
        Id = "standard-fp16", Tier = AgentModelProfileTier.Standard, DisplayName = "Standard",
        Repository = AgentModelPublications.Repository, Folder = AgentModelPublications.Folder,
        Tag = AgentModelPublications.Tag, Revision = AgentModelPublications.Revision,
        WeightsVramBytes = AgentModelProfile.Gib(7.6), KvBytesPerToken = Qwen4BKvBytesPerToken,
        MarginBytes = AgentModelProfile.Gib(2), MinimumRamBytes = AgentModelProfile.Gib(4),
        MaxLength = 8192, MinimumContextTokens = 4096, MaxNewTokens = 1024, MaxToolCallsPerTurn = 12, MaxToolResultBytes = 6144,
        HomologatedContextTokens = 8192, Reasoning = AgentProfileReasoning.PackageDefined,
    };

    /// <summary>Every profile, from the smallest to the largest; the selector walks it backwards.</summary>
    public static IReadOnlyList<AgentModelProfile> All { get; } = [Nano, Lite, StandardInt4, StandardFp16];

    /// <summary>Profiles with a pinned revision, in the same order.</summary>
    public static IReadOnlyList<AgentModelProfile> Published => All.Where(profile => profile.IsPublished).ToArray();

    public static AgentModelProfile? FindById(string? id) =>
        string.IsNullOrEmpty(id) ? null : All.FirstOrDefault(profile => string.Equals(profile.Id, id, StringComparison.Ordinal));

    /// <summary>The profile a downloaded package belongs to, by its install folder; null for any other package.</summary>
    public static AgentModelProfile? FindByInstallFolder(string? folderName) =>
        string.IsNullOrEmpty(folderName) ? null
            : All.FirstOrDefault(profile => string.Equals(profile.InstallFolderName, folderName, StringComparison.OrdinalIgnoreCase));
}
