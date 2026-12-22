using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;

/// <summary>Inputs of a v2 tool response: byte ceiling, whether the profile accepts TOON and the user's preference.</summary>
public sealed record LocalAgentToolResponseOptions(int MaximumBytes, bool AllowsToon, AgentToolResultFormat Preference)
{
    /// <summary>Smallest tabular array that makes TOON worth it in Automatic (study of 17/12/2026: break-even of 2–3 rows).</summary>
    public int ToonMinimumRows { get; init; } = 3;
}
