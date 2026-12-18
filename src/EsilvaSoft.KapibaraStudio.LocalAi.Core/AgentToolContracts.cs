namespace EsilvaSoft.KapibaraStudio.LocalAi.Core;

/// <summary>
/// Tool catalogs a local agent package can declare in <c>agent.toolContract</c>. The catalog is chosen by the loaded
/// package: an absent field keeps the v1 catalog (River 1.3, Ocean 1.x), and an unknown one makes the package unavailable
/// as an agent, as an unknown <c>agentContract</c> does.
/// </summary>
public static class AgentToolContracts
{
    /// <summary>The catalog of the 0.15 releases, implicit when the package declares none.</summary>
    public const string V1 = "kapibara-tools-v1";

    /// <summary>The 0.16.0 catalog trained with Kapi Ocean 2.0 (docs/MVP/contratos/tools-agentes-v2.md).</summary>
    public const string V2 = "kapibara-tools-v2";

    /// <summary>The catalog of a package: its declaration, or <see cref="V1"/> when it declares none.</summary>
    public static string Of(LocalModelMetadata? metadata) => metadata?.Agent?.ToolContract ?? V1;

    /// <summary>
    /// True when this version serves the declared catalog. The v2 catalog answers only with the v2 tool messages, so it
    /// also needs the family's v2 agent contract.
    /// </summary>
    public static bool IsSupported(LocalModelMetadata? metadata, AgentPromptFamily? family) => Of(metadata) switch
    {
        V1 => true,
        V2 => family?.ToolResultsV2ContractId is { } v2 && string.Equals(metadata?.AgentContract, v2, StringComparison.Ordinal),
        _ => false,
    };
}
