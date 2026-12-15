using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Anthropic;


/// <summary>Falha ao criar sessão; a mensagem é fixa em pt-BR e não contém dados da conta, chave ou prompt.</summary>
public sealed class ClaudeProviderUnavailableException(ClaudeAgentUnavailableReason reason)
    : InvalidOperationException(Describe(reason))
{
    public ClaudeAgentUnavailableReason Reason { get; } = reason;

    public static string Describe(ClaudeAgentUnavailableReason reason) => reason switch
    {
        ClaudeAgentUnavailableReason.NotConfigured => "Claude indisponível: nenhuma API Key configurada.",
        ClaudeAgentUnavailableReason.CredentialMissing => "Claude indisponível: a API Key não foi encontrada no cofre.",
        ClaudeAgentUnavailableReason.VaultUnavailable => "Claude indisponível: o cofre de credenciais não está acessível.",
        ClaudeAgentUnavailableReason.CredentialRejected => "Claude indisponível: a API Key foi recusada; configure uma nova chave.",
        ClaudeAgentUnavailableReason.ModelNotAllowed => "Claude indisponível: o modelo escolhido não está permitido.",
        ClaudeAgentUnavailableReason.NoModelSelected => "Claude indisponível: nenhum modelo selecionado.",
        _ => "Claude indisponível.",
    };
}
