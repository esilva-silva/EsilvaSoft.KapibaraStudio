namespace EsilvaSoft.KapibaraStudio.Core.Agents;

/// <summary>
/// Out-of-band notification of the effective provider session (P7-CLP-4, additive). Opaque identifiers and safe ASCII
/// codes only: never a credential, prompt, path or provider text.
/// </summary>
public sealed record AgentProviderSessionUpdate(
    Guid? ConversationId,
    AgentProviderSessionChange Change,
    string? ProviderSessionId,
    string? NoticeCode = null);
