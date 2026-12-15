namespace EsilvaSoft.KapibaraStudio.Core.Agents;

/// <summary>How the edit proposals of a turn are handled. Nothing is ever written to disk by an agent.</summary>
public enum AgentProposalHandling
{
    /// <summary><c>propose_file_edit</c> is not exposed.</summary>
    Disabled = 0,

    /// <summary>The proposal is registered and waits for the user to review it hunk by hunk.</summary>
    ReviewRequired = 1,

    /// <summary>The proposal is applied to the editor buffer (undoable per hunk) and never saved to disk.</summary>
    AutoApplyToBuffer = 2,
}
