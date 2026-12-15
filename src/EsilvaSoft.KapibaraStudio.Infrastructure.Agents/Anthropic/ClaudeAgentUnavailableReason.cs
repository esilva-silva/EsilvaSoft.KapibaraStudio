using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Anthropic;

/// <summary>Motivo seguro de indisponibilidade; nunca carrega texto do provider nem material da chave.</summary>
public enum ClaudeAgentUnavailableReason
{
    None,
    /// <summary>Nenhuma referência de API Key configurada.</summary>
    NotConfigured,
    /// <summary>A referência existe, mas o cofre não tem o item.</summary>
    CredentialMissing,
    /// <summary>Cofre ausente, bloqueado, negado ou prompt de desbloqueio dispensado.</summary>
    VaultUnavailable,
    /// <summary>A Claude API recusou a chave (401) nesta execução do aplicativo; exige nova versão da chave.</summary>
    CredentialRejected,
    /// <summary>O modelo pedido não está na lista permitida da configuração.</summary>
    ModelNotAllowed,
    /// <summary>A configuração não define modelo padrão e a sessão não escolheu um.</summary>
    NoModelSelected,
}
