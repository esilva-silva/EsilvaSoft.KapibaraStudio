namespace EsilvaSoft.KapibaraStudio.LocalAi.Core;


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
        WeightsVramBytes = AgentModelProfile.Gib(3.5), KvBytesPerToken = QwenSmallKvBytesPerToken,
        // Kapi River 1.3 (agent-lite-v1 FP16), GenAI 0.18.0, RX 7800 XT, dedicada + compartilhada; os mesmos valores vêm
        // no measuredMemoryMiB do pacote.
        MeasuredVramPeaks = [new(2048, AgentModelProfile.Mib(6271 + 1270)), new(4096, AgentModelProfile.Mib(12138 + 693)),
            new(8192, AgentModelProfile.Mib(15685 + 10307))],
        MarginBytes = AgentModelProfile.Gib(1), MinimumRamBytes = AgentModelProfile.Gib(2.5),
        MaxLength = 4096, ExperimentalMaxLength = 8192, MinimumContextTokens = 2048, MaxNewTokens = 512, MaxToolCallsPerTurn = 4,
        MaxToolResultBytes = 4096, HomologatedContextTokens = 4096,
        // The package declares the budget (default 256, maximum 512, turn 1024); the profile only caps it at that maximum.
        Reasoning = AgentProfileReasoning.ShortSwitchable, ReasoningBudgetTokens = 512,
    };

    /// <summary>
    /// Kapi River 1.3-b (River-P): Ocean pruned to the Qwen3-1.7B shape, FP16. Its package declares the <c>lite</c> profile; it
    /// is recognized by its model id and stays experimental because it scored below River 1.3, so it is only a manual choice.
    /// </summary>
    public static AgentModelProfile LiteB { get; } = Lite with
    {
        Id = "lite-b", DisplayName = KapiCatalog.RiverB.DisplayName, IsExperimental = true,
        Repository = AgentModelPublications.LiteBRepository, Folder = AgentModelPublications.LiteBFolder,
        Tag = AgentModelPublications.LiteBTag, Revision = AgentModelPublications.LiteBRevision,
        // kd-river-p FP16, GenAI 0.18.0, RX 7800 XT, dedicada + compartilhada.
        MeasuredVramPeaks = [new(2048, AgentModelProfile.Mib(6325 + 693)), new(4096, AgentModelProfile.Mib(12192 + 83)),
            new(8192, AgentModelProfile.Mib(15868 + 10179))],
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
        // Ocean 2.0 is trained on TOON for tabular results; it only takes effect with the v2 tool-result contract.
        AllowsToonToolResults = true,
    };

    /// <summary>Every profile, from the smallest to the largest; the selector walks it backwards.</summary>
    public static IReadOnlyList<AgentModelProfile> All { get; } = [Nano, Lite, LiteB, StandardInt4, StandardFp16, Ocean];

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
            : identity == KapiCatalog.RiverB ? LiteB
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
                && (folderName.EndsWith("-ONNX-" + profile.Folder, StringComparison.OrdinalIgnoreCase)
                    // River 1.2 was published as dml-int4; installed copies keep the Lite profile.
                    || profile.Id == Lite.Id && folderName.EndsWith("-ONNX-dml-int4", StringComparison.OrdinalIgnoreCase)));
}
