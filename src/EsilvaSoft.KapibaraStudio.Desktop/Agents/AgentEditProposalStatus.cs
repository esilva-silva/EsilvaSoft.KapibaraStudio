using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Application.Agents.Editing;
using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.Desktop.Agents;

/// <summary>Aggregated state of a registered proposal, shown as text on its card.</summary>
public enum AgentEditProposalStatus
{
    /// <summary>Registered; every hunk still waits for a decision.</summary>
    Registered,

    /// <summary>Every hunk was applied to the buffer (or kept).</summary>
    Applied,

    /// <summary>Some hunks were applied and others were not.</summary>
    PartiallyApplied,

    /// <summary>Every hunk was discarded or reverted: the buffer keeps the original lines.</summary>
    Discarded,

    /// <summary>At least one hunk can no longer be located and nothing else is pending.</summary>
    Stale,
}
