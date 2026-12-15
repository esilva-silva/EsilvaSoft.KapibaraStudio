namespace EsilvaSoft.KapibaraStudio.Core.Agents;

/// <summary>What happened to the provider-side session of a conversation. Persisted by name only if ever persisted.</summary>
public enum AgentProviderSessionChange
{
    /// <summary>
    /// The provider confirmed <see cref="AgentProviderSessionUpdate.ProviderSessionId"/> as the effective session (new
    /// session validated, or a persisted one resumed). The caller may persist it in the conversation.
    /// </summary>
    Established = 0,

    /// <summary>
    /// The session requested in <see cref="AgentSessionOptions.ResumeProviderSessionId"/> could not be resumed; the
    /// provider continues in a new session without the previous provider-side context. The caller must forget the
    /// persisted ID and show <see cref="AgentProviderSessionUpdate.NoticeCode"/> visibly. The new ID arrives later in an
    /// <see cref="Established"/> update, only once it is validated.
    /// </summary>
    ResumeFallback = 1,
}
