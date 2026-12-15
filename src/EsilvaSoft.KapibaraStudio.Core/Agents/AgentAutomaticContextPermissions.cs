namespace EsilvaSoft.KapibaraStudio.Core.Agents;

/// <summary>Chips added automatically when composing a message (the user can still remove them).</summary>
public sealed record AgentAutomaticContextPermissions
{
    public bool ActiveFile { get; init; } = true;

    public bool TabMetadata { get; init; } = true;
}
