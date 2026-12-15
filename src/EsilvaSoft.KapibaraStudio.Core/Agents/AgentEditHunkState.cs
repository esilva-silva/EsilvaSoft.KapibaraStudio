namespace EsilvaSoft.KapibaraStudio.Core.Agents;

/// <summary>State of one hunk of an edit proposal.</summary>
public enum AgentEditHunkState
{
    /// <summary>Not decided yet; the buffer still has the original lines.</summary>
    Pending = 0,

    /// <summary>The proposed lines were applied to the editor buffer (never saved by the agent).</summary>
    Applied = 1,

    /// <summary>Rejected; the buffer keeps the original lines.</summary>
    Discarded = 2,

    /// <summary>Applied automatically (Automatic mode) and confirmed by the user.</summary>
    Kept = 3,

    /// <summary>Was applied and then reverted to the original lines.</summary>
    Reverted = 4,

    /// <summary>The buffer changed around the hunk; it can no longer be applied or reverted safely.</summary>
    Stale = 5,
}
