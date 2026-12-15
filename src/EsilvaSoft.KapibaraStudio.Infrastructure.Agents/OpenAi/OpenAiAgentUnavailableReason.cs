namespace EsilvaSoft.KapibaraStudio.Infrastructure.Agents.OpenAi;

public enum OpenAiAgentUnavailableReason
{
    None,

    /// <summary>No API key was stored in the vault slot of the provider.</summary>
    CredentialNotConfigured,

    /// <summary>The stored value is not usable as an API key (empty, whitespace, control characters or too long).</summary>
    CredentialMalformed,

    /// <summary>The service answered 401 for this vault reference in this process (invalid, revoked or expired key).</summary>
    CredentialRejected,

    /// <summary>The vault item exists but could not be decoded.</summary>
    CredentialCorrupt,

    VaultUnavailable,
    VaultLocked,
    VaultAccessDenied,

    /// <summary>The user dismissed the vault unlock prompt.</summary>
    VaultPromptCancelled,

    /// <summary>The session did not choose a model and no default model is configured.</summary>
    ModelNotSelected,

    /// <summary>The chosen model is malformed or outside the configured catalog.</summary>
    ModelNotAllowed,
}
