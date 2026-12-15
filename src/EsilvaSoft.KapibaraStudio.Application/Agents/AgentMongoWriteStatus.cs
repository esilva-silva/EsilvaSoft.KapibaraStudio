using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;


public enum AgentMongoWriteStatus
{
    /// <summary>Server acknowledged the single intended effect (create index: or the identical index already existed).</summary>
    Applied = 1,
    /// <summary>Precondition no longer matches (document/index changed) or duplicate key; nothing written.</summary>
    Conflict = 2,
    NotFound = 3,
    /// <summary>Rejected before sending (validation, forbidden operator/option, <c>_id_</c>, oversize, missing approval).</summary>
    InvalidRequest = 4,
    /// <summary>Server denied (RBAC/authorization); nothing written.</summary>
    Forbidden = 5,
    /// <summary>Safe atomic precondition impossible for this target; nothing sent.</summary>
    PreconditionUnavailable = 6,
    /// <summary>Command may have reached the server and the effect is unknown. Never replayed.</summary>
    OutcomeUnknown = 7,
    /// <summary>Failed before anything was sent (connection/target/generation/deadline before dispatch).</summary>
    NotSent = 8,
}
