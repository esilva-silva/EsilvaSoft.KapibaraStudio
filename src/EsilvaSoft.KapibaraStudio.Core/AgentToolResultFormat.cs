namespace EsilvaSoft.KapibaraStudio.Core;

/// <summary>
/// Preferência do formato das respostas de tools do agente local no contrato <c>local-agent-qwen3-v2</c>. Pacotes v1
/// ignoram a preferência e recebem sempre o formato v1.
/// </summary>
public enum AgentToolResultFormat
{
    /// <summary>O Studio decide pela forma dos dados e pelo que o perfil do modelo aceita.</summary>
    Automatic,
    /// <summary>Sempre JSON compacto.</summary>
    Json,
    /// <summary>TOON sempre que os dados forem tabulares e o perfil aceitar; nos demais casos, JSON compacto.</summary>
    Toon,
}
