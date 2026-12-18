namespace EsilvaSoft.KapibaraStudio.Application.Agents;

/// <summary>
/// Tool-message policy pinned by a laboratory run (KapiLab), in place of the package contract and the profile plan. A null
/// member keeps what the session would decide. <see cref="MaximumBytes"/> never raises the package's own ceiling.
/// </summary>
internal sealed record LocalAgentToolResultOverride(bool? ToolResultsV2 = null, bool? AllowsToon = null, int? MaximumBytes = null);
