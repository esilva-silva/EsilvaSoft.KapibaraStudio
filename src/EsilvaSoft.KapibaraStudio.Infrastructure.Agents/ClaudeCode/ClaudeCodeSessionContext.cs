using System.Runtime.CompilerServices;
using System.Threading.Channels;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.Infrastructure.Agents.ClaudeCode;


/// <summary>Dependências e pedidos fixados na criação da sessão (P7-CLP-4).</summary>
internal sealed record ClaudeCodeSessionContext(
    IAgentMcpChannelProvisioner? McpChannel,
    Guid? ConversationId,
    string? ResumeProviderSessionId,
    Action<AgentProviderSessionUpdate>? Observer)
{
    public static ClaudeCodeSessionContext None { get; } = new(null, null, null, null);
}
