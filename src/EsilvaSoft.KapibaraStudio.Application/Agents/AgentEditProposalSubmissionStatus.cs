using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;

/// <summary>Immediate answer of the proposal sink; the user's later decision is not part of it.</summary>
public enum AgentEditProposalSubmissionStatus
{
    /// <summary>Registered; waiting for review (or applied to the buffer in Automatic mode). Nothing was saved to disk.</summary>
    Registered = 0,

    /// <summary>The target is not open/allowed (outside the permitted targets or the workspace).</summary>
    TargetUnavailable = 1,

    /// <summary>The target buffer no longer matches <see cref="AgentEditProposal.BaseTextSha256"/>.</summary>
    BaseChanged = 2,

    /// <summary>Refused for another safe reason (limits, conversation gone).</summary>
    Rejected = 3,
}
