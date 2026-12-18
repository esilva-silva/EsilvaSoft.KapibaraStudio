namespace EsilvaSoft.KapibaraStudio.Application.Agents;

/// <summary>
/// Tool-message policy pinned by a laboratory run (KapiLab), in place of the package contract and the profile plan. A null
/// member keeps what the session would decide. <see cref="MaximumBytes"/> never raises the package's own ceiling.
/// <see cref="ToolsV2"/> pins the <c>kapibara-tools-v2</c> catalog (it only applies with v2 tool messages), and
/// <see cref="ImplementedToolsV2"/> replaces the set of v2 handlers that exist, so a test can exercise the catalog view
/// before every handler lands.
/// </summary>
internal sealed record LocalAgentToolResultOverride(bool? ToolResultsV2 = null, bool? AllowsToon = null, int? MaximumBytes = null,
    bool? ToolsV2 = null, IReadOnlySet<string>? ImplementedToolsV2 = null)
{
    /// <summary>
    /// Sees each composed v2 answer (tool name, the model's arguments and the rendered message), so a laboratory can score
    /// the call the model made instead of the v1 reads it was made of. Never set by the product.
    /// </summary>
    public Action<string, string?, LocalAgentToolResponse>? ComposedObserver { get; init; }
}
