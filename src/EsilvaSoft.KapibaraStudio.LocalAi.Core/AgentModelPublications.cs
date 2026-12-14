namespace EsilvaSoft.KapibaraStudio.LocalAi.Core;

/// <summary>
/// Published local agent package (KT-US09-T02): agent-v2, ONNX GenAI DirectML FP16, tag v0.2.0-preview.
/// The listing is pinned to the tag commit so a later push to the repository cannot change what is installed.
/// The DirectML profiles built on these constants are in <see cref="AgentModelProfiles"/>.
/// </summary>
public static class AgentModelPublications
{
    public const string Repository = "esilva/KapiCoder-Mongo-Agent-ONNX";
    public const string Folder = "dml-fp16";
    public const string Tag = "v0.2.0-preview";
    public const string Revision = "8924b7facc547925a5aaec252110f623897be352";

    /// <summary>Option B of the local agent: agent-v4, same base, contract and recipe (ONNX GenAI DirectML FP16), tag v0.4.0-preview.
    /// Also an unqualified candidate; listed after option A so agent-v2 stays the reference package.</summary>
    public const string OptionBRepository = "esilva/KapiCoder-Mongo-Agent-B-ONNX";
    public const string OptionBFolder = "dml-fp16";
    public const string OptionBTag = "v0.4.0-preview";
    public const string OptionBRevision = "b58f4fcf8bb9b525ca1c38602532333eb8d86869";

    // DirectML profiles of the agent plan. Revisions stay null until each tag is published; an unpinned profile is
    // neither listed for download nor chosen by the selector.

    /// <summary>Nano: Qwen3-0.6B INT4 (agent-nano-v2, k_quant), no reasoning; target 2 GB GPUs. Revision is the tag commit.</summary>
    public const string NanoRepository = "esilva/KapiCoder-Mongo-Agent-Nano-ONNX";
    public const string NanoFolder = "dml-int4";
    public const string NanoTag = "v0.1.0-preview";
    public const string? NanoRevision = "12caaef475aa5309494076a4e9f4a86e79724aed";

    /// <summary>Lite: Qwen3-1.7B INT4 (agent-lite-v1, k_quant_mixed), short switchable reasoning; target 6 GB GPUs. Revision is the tag commit.</summary>
    public const string LiteRepository = "esilva/KapiCoder-Mongo-Agent-Lite-ONNX";
    public const string LiteFolder = "dml-int4";
    public const string LiteTag = "v0.1.0-preview";
    public const string? LiteRevision = "b7018b9cbbe8fcf10ac6e0e6f5e80a2297365b68";

    /// <summary>Standard INT4 (experimental): agent-v2 quantized, added to the Standard repository beside dml-fp16.</summary>
    public const string StandardInt4Folder = "dml-int4";
    public const string StandardInt4Tag = "v0.2.1-preview";
    public const string? StandardInt4Revision = null;

    /// <summary>A pinned hub commit: 40 hexadecimal characters. Placeholders and null mean "not published".</summary>
    public static bool IsPinnedRevision(string? revision) =>
        revision is { Length: 40 } && revision.All(char.IsAsciiHexDigit);
}
