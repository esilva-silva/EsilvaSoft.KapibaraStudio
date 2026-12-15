namespace EsilvaSoft.KapibaraStudio.Desktop.Agents;


/// <summary>
/// Read scope a new session would get for the candidate folder captured in the UI (Files panel): the effective
/// working directory decided by the provider's own policy, whether it is the workspace or the app's dedicated empty
/// folder (every read then asks for approval), and why a candidate was refused. No process is started to build it.
/// </summary>
public sealed record AgentCliReadScope(
    string? CandidateDirectory,
    string? EffectiveDirectory,
    bool UsesWorkspace,
    AgentCliReadScopeRejection Rejection,
    AgentCliProtectedArea ProtectedArea = AgentCliProtectedArea.None,
    AgentCliProtectedRelation Relation = AgentCliProtectedRelation.None,
    bool DedicatedDirectoryUsable = true)
{
    /// <summary>Scope of a provider not managed here (no native reads).</summary>
    public static AgentCliReadScope None { get; } = new(null, null, false, AgentCliReadScopeRejection.NotProvided);

    public bool ReadsRequireApproval => !UsesWorkspace;

    /// <summary>A session cannot start: neither the candidate nor the dedicated folder is usable, or the configuration is invalid.</summary>
    public bool BlocksSending => Rejection == AgentCliReadScopeRejection.ConfigurationInvalid || (!UsesWorkspace && !DedicatedDirectoryUsable);

    /// <summary>The user chose a folder, but it was refused.</summary>
    public bool CandidateRejected => Rejection is not (AgentCliReadScopeRejection.None or AgentCliReadScopeRejection.NotProvided);
}
