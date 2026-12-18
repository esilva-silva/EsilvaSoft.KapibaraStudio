namespace EsilvaSoft.KapibaraStudio.LocalAi.Core;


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
    /// Whether tabular tool results may be rendered as TOON for a package declaring the v2 tool-result contract. Only
    /// profiles whose model is trained on that format enable it; every other profile receives compact JSON.
    /// </summary>
    public bool AllowsToonToolResults { get; init; }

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
