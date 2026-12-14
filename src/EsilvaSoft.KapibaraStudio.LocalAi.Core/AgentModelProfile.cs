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

/// <summary>GPU peak measured on hardware for one generator window (dedicated plus shared), weights and buffers included.</summary>
public readonly record struct AgentVramPeak(int ContextTokens, long VramBytes);

/// <summary>
/// One DirectML variant of the local agent (plan "Agent DirectML", Parte B): where it is published, what it needs from
/// the GPU and the limits the runtime applies to every turn. A profile without a pinned 40-hex revision is not published
/// yet: it is never listed for download nor chosen automatically.
/// </summary>
/// <remarks>
/// Memory figures are planning estimates (weights + KV of <see cref="MaxLength"/> tokens in FP16) until the model
/// repository measures each package on hardware (A6); they are a floor for the selector, not a homologation. A profile
/// with <see cref="MeasuredVramPeaks"/> uses the measured peaks instead: the DirectML prefill grows faster than the KV
/// cache (D61), so the linear estimate underestimates large windows.
/// </remarks>
public sealed record AgentModelProfile
{
    private const long MiB = 1024L * 1024;
    private const long GiB = 1024L * MiB;

    /// <summary>Stable identifier persisted in preferences, such as <c>nano</c> or <c>standard-fp16</c>.</summary>
    public bool IsDew12 { get; init; }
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
    /// <summary>
    /// GPU peaks measured per window, in ascending window order; empty when the profile was not measured. Each peak is
    /// dedicated plus shared memory: what spills to shared memory did not fit the dedicated budget either.
    /// When present they replace <see cref="WeightsVramBytes"/> + <see cref="KvBytesPerToken"/> in the estimate.
    /// </summary>
    public IReadOnlyList<AgentVramPeak> MeasuredVramPeaks { get; init; } = [];
    /// <summary>Free budget kept beyond the estimate: 0.4/1/2 GiB for Nano/Lite/Standard.</summary>
    public required long MarginBytes { get; init; }
    /// <summary>Available physical memory the process needs besides the GPU, for tokenizer, host buffers and paging.</summary>
    public required long MinimumRamBytes { get; init; }
    /// <summary>Generator window (<c>max_length</c>): prompt plus new tokens, set before the generator is created.</summary>
    public required int MaxLength { get; init; }
    /// <summary>
    /// Largest window the package is trained for (Nano 2048, Lite 8192, Standard 16384). Never chosen on its own: the
    /// recommended <see cref="MaxLength"/> stays the default until hardware measurement raises it.
    /// </summary>
    public required int ExperimentalMaxLength { get; init; }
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

    /// <summary>
    /// Installed folder of a package that declared this profile in its metadata, when it differs from
    /// <see cref="InstallFolderName"/> (for example a local export); null for the catalog entry.
    /// </summary>
    public string? PackageFolder { get; init; }

    /// <summary>Folder the agent loads for this profile: the package's own folder, else the download folder.</summary>
    public string FolderName => PackageFolder ?? InstallFolderName;

    /// <summary>Published at a pinned 40-hex commit; only published profiles are listed or selected.</summary>
    public bool IsPublished => AgentModelPublications.IsPinnedRevision(Revision);

    /// <summary>Folder the download installs into: repository name, a dash and the variant folder.</summary>
    public string InstallFolderName => Repository[(Repository.IndexOf('/') + 1)..] + "-" + Folder;

    /// <summary>
    /// Estimated GPU memory for a window of <paramref name="contextTokens"/>, without the margin. With measured peaks:
    /// the peak of the smallest measured window that covers it; beyond the largest one, that peak grown quadratically
    /// (the prefill attention scores are L×L). Without them: weights plus the KV cache of the window.
    /// </summary>
    public long EstimatedVramBytes(int contextTokens)
    {
        var tokens = Math.Max(0, contextTokens);
        if (MeasuredVramPeaks.Count == 0) return WeightsVramBytes + KvBytesPerToken * tokens;
        foreach (var peak in MeasuredVramPeaks)
            if (peak.ContextTokens >= tokens) return peak.VramBytes;
        var largest = MeasuredVramPeaks[^1];
        var ratio = (double)tokens / largest.ContextTokens;
        return (long)Math.Ceiling(largest.VramBytes * ratio * ratio);
    }

    /// <summary>Estimated GPU memory at the full window of the profile, without the margin.</summary>
    public long MinimumVramBytes => EstimatedVramBytes(MaxLength);

    /// <summary>
    /// This profile with the limits a package declares in its <c>profile</c> block. Declared values win; what the package
    /// leaves out keeps the built-in value. Measured peaks per window (<c>byContext</c>) replace the built-in table. A
    /// single measured GPU peak is taken at its measured window (else <c>maxLength</c>) and scales every peak of the
    /// built-in table so the one at that window matches it; a planned target never overrides a measured table. Without a
    /// built-in table, the weights estimate is the declared (measured or planned) peak minus that window's KV cache.
    /// </summary>
    public AgentModelProfile WithPackage(LocalModelAgentProfileMetadata? package, string folder)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(folder);
        var profile = string.Equals(folder, InstallFolderName, StringComparison.OrdinalIgnoreCase) ? this : this with { PackageFolder = folder };
        if (package is null) return profile;
        var maxLength = package.MaxLength;
        var peakWindow = package.MeasuredVramPeakMiB is null ? maxLength : package.MeasuredContextTokens ?? maxLength;
        var peaks = MeasuredVramPeaks;
        if (package.MeasuredVramPeaksByContext.Count > 0) peaks = package.MeasuredVramPeaksByContext;
        else if (package.MeasuredVramPeakMiB is not null && package.VramPeakMiB is { } declared && peaks.Count > 0)
        {
            var scale = (double)(declared * MiB) / EstimatedVramBytes(peakWindow);
            peaks = [.. peaks.Select(peak => peak with { VramBytes = (long)Math.Ceiling(peak.VramBytes * scale) })];
        }
        return profile with
        {
            MeasuredVramPeaks = peaks,
            MaxLength = maxLength,
            ExperimentalMaxLength = package.ExperimentalMaxLength ?? Math.Max(maxLength, ExperimentalMaxLength),
            MinimumContextTokens = Math.Min(MinimumContextTokens, maxLength),
            MarginBytes = package.ReserveMarginMiB is { } margin ? margin * MiB : MarginBytes,
            WeightsVramBytes = package.VramPeakMiB is { } peak ? Math.Max(0, peak * MiB - KvBytesPerToken * peakWindow) : WeightsVramBytes,
            MinimumRamBytes = package.RamPeakMiB is { } ram ? ram * MiB : MinimumRamBytes,
            MaxNewTokens = package.MaxNewTokensPerGeneration ?? MaxNewTokens,
            MaxToolCallsPerTurn = package.MaxToolCallsPerTurn ?? MaxToolCallsPerTurn,
            MaxToolResultBytes = package.MaxToolResultBytes ?? MaxToolResultBytes,
            HomologatedContextTokens = package.HomologatedContextTokens ?? maxLength,
        };
    }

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
        Id = "nano", Tier = AgentModelProfileTier.Nano, DisplayName = KapiCatalog.Dew.DisplayName,
        Repository = AgentModelPublications.NanoRepository, Folder = AgentModelPublications.NanoFolder,
        Tag = AgentModelPublications.NanoTag, Revision = AgentModelPublications.NanoRevision,
        WeightsVramBytes = AgentModelProfile.Gib(0.9), KvBytesPerToken = QwenSmallKvBytesPerToken,
        // GenAI 0.18.0, RX 7800 XT, processo novo, cenário longo enchendo a janela: agent-nano-v2 INT4 k_quant, dedicada +
        // compartilhada. Valem para o v0.2.0-preview (mesma arquitetura e receita), publicado sem measuredMemoryMiB.
        MeasuredVramPeaks = [new(512, AgentModelProfile.Mib(993 + 310)), new(1024, AgentModelProfile.Mib(1498 + 389)),
            new(2048, AgentModelProfile.Mib(3518 + 52)), new(4096, AgentModelProfile.Mib(7848 + 59))],
        MarginBytes = AgentModelProfile.Gib(0.4), MinimumRamBytes = AgentModelProfile.Gib(1.2),
        MaxLength = 4096, ExperimentalMaxLength = 4096, MinimumContextTokens = 512, MaxNewTokens = 192, MaxToolCallsPerTurn = 3, MaxToolResultBytes = 768,
        HomologatedContextTokens = 1024,
        // v0.2.0-preview: the package declares the budget (default 256, maximum 512, turn 1024) and starts with reasoning off;
        // the profile only caps it at that maximum, as in Lite.
        Reasoning = AgentProfileReasoning.ShortSwitchable, ReasoningBudgetTokens = 512,
    };

    public static AgentModelProfile Lite { get; } = new()
    {
        Id = "lite", Tier = AgentModelProfileTier.Lite, DisplayName = KapiCatalog.River.DisplayName,
        Repository = AgentModelPublications.LiteRepository, Folder = AgentModelPublications.LiteFolder,
        Tag = AgentModelPublications.LiteTag, Revision = AgentModelPublications.LiteRevision,
        WeightsVramBytes = AgentModelProfile.Gib(2.5), KvBytesPerToken = QwenSmallKvBytesPerToken,
        // D86, Lite v1 INT4 k_quant_mixed (receita de publicação, decisão de 13/12/2026), dedicada + compartilhada.
        MeasuredVramPeaks = [new(2048, AgentModelProfile.Mib(4054 + 974)), new(4096, AgentModelProfile.Mib(10948 + 331)),
            new(8192, AgentModelProfile.Mib(15935 + 8899))],
        MarginBytes = AgentModelProfile.Gib(1), MinimumRamBytes = AgentModelProfile.Gib(2.5),
        MaxLength = 4096, ExperimentalMaxLength = 8192, MinimumContextTokens = 2048, MaxNewTokens = 512, MaxToolCallsPerTurn = 4,
        MaxToolResultBytes = 4096, HomologatedContextTokens = 4096,
        // The package declares the budget (default 256, maximum 512, turn 1024); the profile only caps it at that maximum.
        Reasoning = AgentProfileReasoning.ShortSwitchable, ReasoningBudgetTokens = 512,
    };

    public static AgentModelProfile StandardInt4 { get; } = new()
    {
        Id = "standard-int4", Tier = AgentModelProfileTier.Standard, DisplayName = "Standard INT4", IsExperimental = true,
        Repository = AgentModelPublications.Repository, Folder = AgentModelPublications.StandardInt4Folder,
        Tag = AgentModelPublications.StandardInt4Tag, Revision = AgentModelPublications.StandardInt4Revision,
        WeightsVramBytes = AgentModelProfile.Gib(3.5), KvBytesPerToken = Qwen4BKvBytesPerToken,
        // D61/D52, Standard INT4 b32, dedicada + compartilhada: em 8192 o excedente transborda para a compartilhada.
        MeasuredVramPeaks = [new(4096, AgentModelProfile.Mib(13588 + 983)), new(8192, AgentModelProfile.Mib(16016 + 27975))],
        MarginBytes = AgentModelProfile.Gib(2), MinimumRamBytes = AgentModelProfile.Gib(4),
        MaxLength = 8192, ExperimentalMaxLength = 16384, MinimumContextTokens = 4096, MaxNewTokens = 1024, MaxToolCallsPerTurn = 12,
        MaxToolResultBytes = 6144,
        HomologatedContextTokens = 8192, Reasoning = AgentProfileReasoning.PackageDefined,
    };

    public static AgentModelProfile StandardFp16 { get; } = new()
    {
        Id = "standard-fp16", Tier = AgentModelProfileTier.Standard, DisplayName = KapiCatalog.Classic.DisplayName,
        Repository = AgentModelPublications.Repository, Folder = AgentModelPublications.Folder,
        Tag = AgentModelPublications.Tag, Revision = AgentModelPublications.Revision,
        WeightsVramBytes = AgentModelProfile.Gib(7.6), KvBytesPerToken = Qwen4BKvBytesPerToken,
        // D61/D52, Standard FP16, dedicada + compartilhada: em 8192 o excedente transborda para a compartilhada.
        MeasuredVramPeaks = [new(4096, AgentModelProfile.Mib(15882 + 3261)), new(8192, AgentModelProfile.Mib(16006 + 33479))],
        MarginBytes = AgentModelProfile.Gib(2), MinimumRamBytes = AgentModelProfile.Gib(4),
        MaxLength = 8192, ExperimentalMaxLength = 16384, MinimumContextTokens = 4096, MaxNewTokens = 1024, MaxToolCallsPerTurn = 12,
        MaxToolResultBytes = 6144,
        HomologatedContextTokens = 8192, Reasoning = AgentProfileReasoning.PackageDefined,
    };

    // Same FP16 architecture. Retain conservative planning limits until Ocean has its own measurements.
    public static AgentModelProfile Ocean { get; } = StandardFp16 with
    {
        Id = "ocean-fp16", DisplayName = KapiCatalog.Ocean.DisplayName,
        Repository = AgentModelPublications.OptionBRepository, Folder = AgentModelPublications.OptionBFolder,
        Revision = AgentModelPublications.OptionBRevision, Tag = AgentModelPublications.OptionBTag,
    };

    /// <summary>Every profile, from the smallest to the largest; the selector walks it backwards.</summary>
    public static IReadOnlyList<AgentModelProfile> All { get; } = [Nano, Lite, StandardInt4, StandardFp16, Ocean];

    /// <summary>Profiles with a pinned revision, in the same order.</summary>
    public static IReadOnlyList<AgentModelProfile> Published => All.Where(profile => profile.IsPublished).ToArray();

    public static AgentModelProfile? FindById(string? id) =>
        string.IsNullOrEmpty(id) ? null : All.FirstOrDefault(profile => string.Equals(profile.Id, id, StringComparison.Ordinal));

    /// <summary>
    /// The profile a package declares in its <c>profile</c> block: an exact id, or <c>standard</c> resolved by the variant
    /// (<c>dml-int4…</c> is Standard INT4, anything else Standard FP16). Null for an unknown id.
    /// </summary>
    public static AgentModelProfile? FindForPackage(LocalModelAgentProfileMetadata? package) =>
        package is null ? null
            : FindById(package.Id) ?? (package.Id == "standard"
                ? package.Variant?.StartsWith("dml-int4", StringComparison.OrdinalIgnoreCase) == true ? StandardInt4 : StandardFp16
                : null);

    /// <summary>
    /// The profile of an installed agent package: from its metadata <c>profile</c> block when present, else from the
    /// download folder name. The result carries the package's limits and folder (<see cref="AgentModelProfile.WithPackage"/>).
    /// </summary>
    public static AgentModelProfile? ForInstalledPackage(string folderName, LocalModelMetadata? metadata)
    {
        var declared = FindForPackage(metadata?.AgentProfile);
        // A block naming an unknown profile is not applied to the profile the folder name suggests.
        var identity = KapiCatalog.Installed(folderName, metadata);
        var profile = identity == KapiCatalog.Ocean ? Ocean
            : identity == KapiCatalog.Classic ? FindByInstallFolder(folderName) ?? StandardFp16
            : declared ?? FindByInstallFolder(folderName);
        if (profile is null) return null;
        var installed = profile.WithPackage(declared is null ? null : metadata!.AgentProfile, folderName);
        if (metadata?.IsDew12 == true) installed = installed with { IsDew12 = true };
        if (identity == KapiCatalog.Dew && (metadata?.Reasoning is { Supported: false } || metadata?.Name?.Contains("agent-nano-v2", StringComparison.Ordinal) == true))
            installed = installed with { Reasoning = AgentProfileReasoning.None };
        return identity is null || metadata?.Version is null ? installed : installed with { DisplayName = identity.Title(metadata?.Version) };
    }

    /// <summary>The profile a downloaded package belongs to, by its install folder; null for any other package.</summary>
    public static AgentModelProfile? FindByInstallFolder(string? folderName) =>
        string.IsNullOrEmpty(folderName) ? null
            : All.FirstOrDefault(profile => string.Equals(profile.InstallFolderName, folderName, StringComparison.OrdinalIgnoreCase)
                || KapiCatalog.Find(profile.Repository) is { } model && model.Matches(folderName)
                && folderName.EndsWith("-ONNX-" + profile.Folder, StringComparison.OrdinalIgnoreCase));
}
