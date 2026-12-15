namespace EsilvaSoft.KapibaraStudio.Core.Agents;

/// <summary>Targets that <c>propose_file_edit</c> may propose changes to (proposals only; nothing is saved to disk).</summary>
public sealed record AgentEditProposalPermissions
{
    public bool ActiveFile { get; init; } = true;

    public bool OtherWorkspaceFiles { get; init; }
}
