namespace EsilvaSoft.KapibaraStudio.LocalAi.Core;

/// <summary>
/// Ocean Classic (agent-v2), ONNX GenAI DirectML FP16.
/// The listing is pinned to the tag commit so a later push to the repository cannot change what is installed.
/// The DirectML profiles built on these constants are in <see cref="AgentModelProfiles"/>.
/// </summary>
public static class AgentModelPublications
{
    public static string Repository => KapiCatalog.Classic.Repository;
    public const string Folder = "dml-fp16";
    public static string Tag => KapiCatalog.Classic.Tag;
    public static string Revision => KapiCatalog.Classic.Revision!;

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
    /// GPUs. Revision is the tag commit; v0.1.0-preview (agent-nano-v2, no reasoning) stays on the hub at 12caaef.
    /// </summary>
    public static string NanoRepository => KapiCatalog.Dew.Repository;
    public const string NanoFolder = "dml-int4";
    public static string NanoTag => KapiCatalog.Dew.Tag;
    public static string NanoRevision => KapiCatalog.Dew.Revision!;

    /// <summary>Lite: Qwen3-1.7B INT4 (agent-lite-v1, k_quant_mixed), short switchable reasoning; target 6 GB GPUs. Revision is the tag commit.</summary>
    public static string LiteRepository => KapiCatalog.River.Repository;
    public const string LiteFolder = "dml-int4";
    public static string LiteTag => KapiCatalog.River.Tag;
    public static string LiteRevision => KapiCatalog.River.Revision!;

    /// <summary>Standard INT4 (experimental): agent-v2 quantized, added to the Standard repository beside dml-fp16.</summary>
    public const string StandardInt4Folder = "dml-int4";
    public const string StandardInt4Tag = "v0.2.1-preview";
    public const string? StandardInt4Revision = null;

    /// <summary>A pinned hub commit: 40 hexadecimal characters. Placeholders and null mean "not published".</summary>
    public static bool IsPinnedRevision(string? revision) =>
        revision is { Length: 40 } && revision.All(char.IsAsciiHexDigit);
}
