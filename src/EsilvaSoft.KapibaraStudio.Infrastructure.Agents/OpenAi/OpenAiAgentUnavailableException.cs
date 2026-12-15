namespace EsilvaSoft.KapibaraStudio.Infrastructure.Agents.OpenAi;


/// <summary>Typed refusal to create a session; the message is a fixed pt-BR sentence without secret material.</summary>
public sealed class OpenAiAgentUnavailableException(OpenAiAgentUnavailableReason reason)
    : InvalidOperationException(Describe(reason))
{
    public OpenAiAgentUnavailableReason Reason { get; } = reason;

    public static string Describe(OpenAiAgentUnavailableReason reason) => reason switch
    {
        OpenAiAgentUnavailableReason.CredentialNotConfigured => "Nenhuma API Key OpenAI foi guardada no cofre.",
        OpenAiAgentUnavailableReason.CredentialMalformed => "A API Key OpenAI guardada no cofre é inválida.",
        OpenAiAgentUnavailableReason.CredentialRejected =>
            "A OpenAI recusou a API Key guardada (inválida, revogada ou expirada). Substitua a chave.",
        OpenAiAgentUnavailableReason.CredentialCorrupt => "O item da API Key OpenAI no cofre está ilegível.",
        OpenAiAgentUnavailableReason.VaultUnavailable => "O cofre do sistema operacional está indisponível.",
        OpenAiAgentUnavailableReason.VaultLocked => "O cofre do sistema operacional está bloqueado.",
        OpenAiAgentUnavailableReason.VaultAccessDenied => "O acesso ao cofre do sistema operacional foi negado.",
        OpenAiAgentUnavailableReason.VaultPromptCancelled => "O desbloqueio do cofre foi cancelado.",
        OpenAiAgentUnavailableReason.ModelNotSelected => "Nenhum modelo OpenAI foi escolhido.",
        OpenAiAgentUnavailableReason.ModelNotAllowed => "O modelo OpenAI escolhido não é permitido.",
        _ => "Provider OpenAI indisponível.",
    };
}
