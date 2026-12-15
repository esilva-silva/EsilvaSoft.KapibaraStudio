using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.Infrastructure.Agents.ClaudeCode;

/// <summary>Entrada do turno capturada antes do primeiro await.</summary>
internal sealed record ClaudeCodeTurnInput(
    string UserMessage,
    string? AuthorizedContext,
    AgentTurnPlan? Plan,
    string? SystemPrompt,
    IReadOnlyList<AgentContextAttachment> Attachments,
    AgentProviderPermissions? Permissions,
    Guid? ConversationId,
    AgentWorkspaceContext? WorkspaceContext);
