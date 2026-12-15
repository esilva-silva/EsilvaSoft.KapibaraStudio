using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Anthropic;


/// <summary>
/// Disponibilidade calculada sem rede. <see cref="Capabilities"/> são as efetivas neste estado (contrato comum
/// <see cref="AgentProviderCapabilities"/>): indisponível declara apenas uso de rede.
/// </summary>
public sealed record ClaudeAgentAvailability(
    bool IsAvailable,
    ClaudeAgentUnavailableReason Reason,
    AgentProviderCapabilities Capabilities,
    string? ModelId = null);
