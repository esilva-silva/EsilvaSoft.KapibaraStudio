namespace EsilvaSoft.KapibaraStudio.LocalAi.Core;

/// <summary>
/// Optional <c>profile</c> block (schema <c>kapi-agent-profile-v1</c>) of a DirectML agent package: which profile the
/// package serves and the limits the model repository measured or planned for it. When present it governs the
/// profile's limits; the built-in <see cref="AgentModelProfiles"/> table only fills what the package leaves out.
/// </summary>
public sealed record LocalModelAgentProfileMetadata
{
    public const string Schema = "kapi-agent-profile-v1";

    /// <summary>Profile identifier: <c>nano</c>, <c>lite</c>, <c>standard</c> or a full id such as <c>standard-int4</c>.</summary>
    public required string Id { get; init; }
    /// <summary>Export variant, such as <c>dml-int4-b32</c> or <c>dml-fp16</c>.</summary>
    public string? Variant { get; init; }
    public string? ExecutionProvider { get; init; }
    /// <summary>Hardware class the profile targets; informative, never a gate.</summary>
    public string? TargetHardware { get; init; }
    /// <summary>Dedicated memory of the target class (2048/6144/16384 MiB); informative, the live DXGI budget decides.</summary>
    public int? MinimumDedicatedVramMiB { get; init; }
    public int? ReserveMarginMiB { get; init; }
    /// <summary>Recommended generator window (<c>max_length</c>).</summary>
    public required int MaxLength { get; init; }
    /// <summary>Largest window the package was trained for; only a homologation may raise the default to it.</summary>
    public int? ExperimentalMaxLength { get; init; }
    public int? MaxNewTokensPerGeneration { get; init; }
    public int? MaxToolCallsPerTurn { get; init; }
    public int? MaxToolResultBytes { get; init; }
    public int? ConcurrentGenerations { get; init; }
    /// <summary>Planned peaks (<c>memoryTargetsMiB</c>): dedicated GPU memory and private RAM.</summary>
    public int? TargetVramPeakMiB { get; init; }
    public int? TargetRamPeakMiB { get; init; }
    /// <summary>
    /// Measured peaks (<c>measuredMemoryMiB</c>) at <see cref="MeasuredContextTokens"/>; null until the package is
    /// measured on hardware. Dedicated and shared GPU memory come apart (<c>vramDedicatedPeak</c>, <c>vramSharedPeak</c>).
    /// </summary>
    public int? MeasuredVramPeakMiB { get; init; }
    public int? MeasuredVramSharedPeakMiB { get; init; }
    public int? MeasuredRamPeakMiB { get; init; }
    /// <summary>Window of the measured peaks (<c>contextTokens</c>); <see cref="MaxLength"/> when omitted.</summary>
    public int? MeasuredContextTokens { get; init; }
    /// <summary>
    /// Measured GPU peaks per window (<c>byContext</c>), dedicated plus shared, in ascending window order; empty when the
    /// package measured a single window. When present they replace the built-in table of the profile.
    /// </summary>
    public IReadOnlyList<AgentVramPeak> MeasuredVramPeaksByContext { get; init; } = [];
    public int? HomologatedContextTokens { get; init; }

    /// <summary>Measured peak (dedicated plus shared) when known, otherwise the planned one.</summary>
    public int? VramPeakMiB => MeasuredVramPeakMiB + (MeasuredVramSharedPeakMiB ?? 0) ?? TargetVramPeakMiB;
    public int? RamPeakMiB => MeasuredRamPeakMiB ?? TargetRamPeakMiB;
}
