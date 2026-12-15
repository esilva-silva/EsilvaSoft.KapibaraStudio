using System.Collections.Concurrent;
using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;

/// <summary>Captured, per-turn context for native provider tool calls. Never keyed by the stable provider principal.</summary>
public sealed record AgentNativeChatTurnScope(
    Guid SessionId, Guid TurnId, string ProviderId, AgentTurnPlan Plan,
    AgentProviderPermissions Permissions, AgentWorkspaceContext? WorkspaceContext)
{
    public Guid ConversationId { get; init; }

    /// <summary>
    /// Whether the active editor buffer was resolved as a redacted attachment for this exact native chat turn.
    /// Defaults to false so an incomplete native scope fails closed.
    /// </summary>
    public bool ActiveFileAttachmentResolved { get; init; }

    /// <summary>Whether the attachment exactly matches this turn's captured buffer, tab and revision.</summary>
    public bool ActiveFileAttachmentMatchesSnapshot { get; init; }
}
