namespace EsilvaSoft.KapibaraStudio.Infrastructure.Agents.ClaudeCode;


/// <summary>Falha ao criar sessão; mensagem fixa em pt-BR, sem dados da conta, caminhos ou saída do CLI.</summary>
public sealed class ClaudeCodeUnavailableException(ClaudeCodeUnavailableReason reason)
    : InvalidOperationException(Describe(reason))
{
    public ClaudeCodeUnavailableReason Reason { get; } = reason;

    public static string Describe(ClaudeCodeUnavailableReason reason) => reason switch
    {
        ClaudeCodeUnavailableReason.ExecutableNotFound => "Claude (assinatura) indisponível: o Claude Code não foi encontrado. Instale-o pelo canal oficial.",
        ClaudeCodeUnavailableReason.UnsupportedExecutable => "Claude (assinatura) indisponível: só foi encontrado um atalho/script do Claude Code; é necessário o executável nativo.",
        ClaudeCodeUnavailableReason.VersionTooLow => "Claude (assinatura) indisponível: atualize o Claude Code.",
        ClaudeCodeUnavailableReason.VersionUnreadable or ClaudeCodeUnavailableReason.ProbeFailed =>
            "Claude (assinatura) indisponível: não foi possível verificar o Claude Code instalado.",
        ClaudeCodeUnavailableReason.ProbeTimedOut => "Claude (assinatura) indisponível: o Claude Code não respondeu a tempo.",
        ClaudeCodeUnavailableReason.NotLoggedIn => "Claude (assinatura) indisponível: entre pelo Claude Code.",
        ClaudeCodeUnavailableReason.NonSubscriptionAuthentication =>
            "Claude Code bloqueado: o método de autenticação informado não pôde ser classificado.",
        ClaudeCodeUnavailableReason.BlockedEnvironment =>
            "Claude (assinatura) bloqueado: há variável de ambiente que muda a autenticação ou o destino do Claude Code.",
        ClaudeCodeUnavailableReason.AuthStatusUnreadable => "Claude (assinatura) indisponível: o estado de login do Claude Code não pôde ser lido.",
        ClaudeCodeUnavailableReason.ModelNotAllowed => "Claude (assinatura) indisponível: o modelo escolhido não está permitido.",
        ClaudeCodeUnavailableReason.ModelUnavailableForSubscription =>
            "Claude (assinatura) não conseguiu usar este modelo. Atualize o Claude Code ou escolha outro modelo da lista permitida.",
        ClaudeCodeUnavailableReason.NoModelSelected => "Claude (assinatura) indisponível: nenhum modelo selecionado.",
        ClaudeCodeUnavailableReason.InvalidConfiguration => "Claude (assinatura) indisponível: configuração inválida.",
        _ => "Claude (assinatura) indisponível.",
    };
}
