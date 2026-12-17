namespace EsilvaSoft.KapibaraStudio.LocalAi.Core;

/// <summary>
/// Ocean Classic (agent-v2), ONNX GenAI DirectML FP16. Its repository left the hub: since 0.16.0 it has no pinned revision,
/// so it is no longer listed for download; installed packages keep being recognized.
/// Every other listing is pinned to the tag commit so a later push to the repository cannot change what is installed.
/// The DirectML profiles built on these constants are in <see cref="AgentModelProfiles"/>.
/// </summary>
public static class AgentModelPublications
{
    public static string Repository => KapiCatalog.Classic.Repository;
    public const string Folder = "dml-fp16";
    public static string Tag => KapiCatalog.Classic.Tag;
    public static string? Revision => KapiCatalog.Classic.Revision;

    /// <summary>Kapi Ocean (agent-v4), ONNX GenAI DirectML FP16.
    /// Flagship status does not imply hardware qualification.</summary>
    public static string OptionBRepository => KapiCatalog.Ocean.Repository;
    public const string OptionBFolder = "dml-fp16";
    public static string OptionBTag => KapiCatalog.Ocean.Tag;
    public static string OptionBRevision => KapiCatalog.Ocean.Revision!;

    // DirectML profiles of the agent plan. Revisions stay null until each tag is published; an unpinned profile is
    // neither listed for download nor chosen by the selector.

    /// <summary>
    /// Nano: Qwen3-0.6B INT4 k_quant (agent-nano v3, v0.2.0-preview), short switchable reasoning off by default; target 2 GB
    /// GPUs. Its repository left the hub: since 0.16.0 it has no pinned revision and is no longer listed for download;
    /// installed packages keep being recognized.
    /// </summary>
    public static string NanoRepository => KapiCatalog.Dew.Repository;
    public const string NanoFolder = "dml-int4";
    public static string NanoTag => KapiCatalog.Dew.Tag;
    public static string? NanoRevision => KapiCatalog.Dew.Revision;

    /// <summary>Lite: Kapi River 1.3, Qwen3-1.7B FP16 (agent-lite-v1), short switchable reasoning. Revision is the tag commit.
    /// Since 1.3 only dml-fp16 is published; the INT4 1.2 package is not on the hub.</summary>
    public static string LiteRepository => KapiCatalog.River.Repository;
    public const string LiteFolder = "dml-fp16";
    public static string LiteTag => KapiCatalog.River.Tag;
    public static string LiteRevision => KapiCatalog.River.Revision!;

    /// <summary>Lite B: Kapi River 1.3-b (River-P), same Qwen3-1.7B shape in FP16; evaluation-only, below River 1.3.</summary>
    public static string LiteBRepository => KapiCatalog.RiverB.Repository;
    public const string LiteBFolder = "dml-fp16";
    public static string LiteBTag => KapiCatalog.RiverB.Tag;
    public static string LiteBRevision => KapiCatalog.RiverB.Revision!;

    /// <summary>Standard INT4 (experimental): agent-v2 quantized, added to the Standard repository beside dml-fp16.</summary>
    public const string StandardInt4Folder = "dml-int4";
    public const string StandardInt4Tag = "v0.2.1-preview";
    public const string? StandardInt4Revision = null;

    /// <summary>A pinned hub commit: 40 hexadecimal characters. Placeholders and null mean "not published".</summary>
    public static bool IsPinnedRevision(string? revision) =>
        revision is { Length: 40 } && revision.All(char.IsAsciiHexDigit);
}
