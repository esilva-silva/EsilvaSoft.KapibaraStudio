namespace EsilvaSoft.KapibaraStudio.Core;

/// <summary>No URI, profile name, environment key, or environment value is included.</summary>
public sealed record LegacyCredentialInventory(
    IReadOnlyList<LegacyCredentialFinding> ProfileFindings,
    int EnvironmentValueCount)
{
    /// <summary>Number of findings, not distinct profiles; one profile may have multiple categories.</summary>
    public int ProfileFindingCount => ProfileFindings.Count;
}
