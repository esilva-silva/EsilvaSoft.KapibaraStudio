using System.Text.Json;

namespace EsilvaSoft.KapibaraStudio.Infrastructure.Agents.ClaudeCode;

/// <summary>Método efetivo de autenticação observado na CLI oficial, que controla a credencial e a cobrança.</summary>
public enum ClaudeCodeAuthKind
{
    /// <summary>Conta claude.ai com assinatura, sem chave de API em uso.</summary>
    Subscription,

    NotLoggedIn,

    /// <summary><c>apiKeySource</c> presente (ex.: <c>ANTHROPIC_API_KEY</c>): cobrança pela API.</summary>
    ApiKey,

    /// <summary><c>apiKeyHelper</c> de configuração: cobrança pela API.</summary>
    ApiKeyHelper,

    /// <summary>Token no ambiente (<c>ANTHROPIC_AUTH_TOKEN</c> ou <c>CLAUDE_CODE_OAUTH_TOKEN</c>), indistinguíveis por status.</summary>
    EnvironmentToken,

    /// <summary>Provedor de nuvem (Bedrock, Vertex, Foundry) ou outro <c>apiProvider</c>.</summary>
    CloudProvider,

    /// <summary>Variável de ambiente que muda cobrança/destino ou indica outra sessão Claude Code hospedeira.</summary>
    BlockedEnvironment,

    /// <summary>Logado por método desconhecido ou conta sem assinatura.</summary>
    UnsupportedMethod,

    /// <summary>Saída ausente, grande demais, não JSON ou sem os campos obrigatórios.</summary>
    Unreadable,
}
