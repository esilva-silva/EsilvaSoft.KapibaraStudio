using System.Collections.Concurrent;
using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;

/// <summary>
/// Trusted state of one per-session MCP channel (for example the <c>claude-code</c> provider of one conversation): the
/// enrolled channel and principal, and the plan of the turn in progress. It is created and updated only by trusted
/// composition (the channel provisioner, driven by the provider adapter before each turn), never from tool arguments,
/// MCP client names or model output. Without a plan nothing is exposed.
/// </summary>
public sealed record AgentMcpSessionScope(
    Guid ChannelId,
    Guid PrincipalId,
    string ProviderId,
    Guid ConversationId,
    AgentTurnPlan? Plan = null,
    AgentProviderPermissions? Permissions = null,
    bool Closed = false,
    AgentWorkspaceContext? WorkspaceContext = null,
    ConcurrentDictionary<string, byte>? SessionApprovals = null,
    object? ApprovalGate = null,
    long Generation = 0)
{
    /// <summary>Native-turn attestation that the active buffer was resolved and sent as an attachment; null for MCP channels.</summary>
    public bool? ActiveFileAttachmentResolved { get; init; }

    /// <summary>Native-turn attestation that the attachment matches the captured buffer; null for MCP channels.</summary>
    public bool? ActiveFileAttachmentMatchesSnapshot { get; init; }

    /// <summary>
    /// Whether the current turn exposes <paramref name="toolName"/> (registry name, without the MCP prefix). The
    /// permission-prompt tool is exposed only when the plan requires confirmations.
    /// </summary>
    public bool Exposes(string? toolName) =>
        toolName is not null && !Closed && Plan is { IsBlocked: false } plan && Permissions is not null &&
        (toolName == AgentToolRegistry.ApproveToolName
            ? plan.RequiresPermissionPromptTool
            : plan.ProductTools.Contains(toolName, StringComparer.Ordinal));

    /// <summary><c>AllowedConnectionIds</c>: null means every connection; an empty list means none.</summary>
    public bool AllowsConnection(Guid connectionId) =>
        connectionId != Guid.Empty && !Closed && Plan is { IsBlocked: false } plan &&
        (plan.AllowedConnectionIds is null || plan.AllowedConnectionIds.Contains(connectionId));
}
