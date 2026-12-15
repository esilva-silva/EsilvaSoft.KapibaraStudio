namespace EsilvaSoft.KapibaraStudio.Application.Agents;

/// <summary>
/// Metadata and captured-output catalog. Historical stage values stay readable but never restore removed tools.
/// Composing the registry in DI does not grant permissions by itself.
/// </summary>
public enum AgentToolExposureStage
{
    /// <summary>No tool is discoverable or executable. Default for every registry instance.</summary>
    None = 0,

    /// <summary>
    /// Metadata tools, ordinary/Atlas indexes, cached schema, workspace context and captured execution outputs;
    /// mediated proposals, opt-in create-only workspace files and permission prompts. No document query or MongoDB mutation.
    /// </summary>
    Metadata = 1,

    /// <summary>Legacy value retained for compatibility; releases no additional tools.</summary>
    LiteralQueries = 2,

    /// <summary>Legacy value retained for compatibility; releases no additional tools.</summary>
    DerivedReads = 3,

    /// <summary>
    /// Legacy value retained for compatibility; even explicit write flags release no MongoDB tool.
    /// </summary>
    UnitaryWrites = 4
}
