using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;


/// <summary>
/// Provides the per-session local MCP channel of an integrated provider (today <c>claude-code</c>): starts the broker on
/// demand, enrolls a channel/principal for the session, keeps its grants equal to the current turn plan and revokes it
/// when the session closes. It is independent of the user's opt-in for external MCP clients: a session channel is an
/// internal channel of the IDE and is accepted by the broker even when external clients are disabled.
/// </summary>
public interface IAgentMcpChannelProvisioner
{
    /// <summary>Platform fact for <see cref="AgentPlatformFacts.ProductToolsAvailable"/>.</summary>
    bool ProductToolsAvailable { get; }

    /// <summary>Opens the channel of one provider session. Nothing is exposed until a turn plan is bound.</summary>
    Task<AgentMcpChannelProvisioning> OpenSessionAsync(string providerId, Guid conversationId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Binds the plan of the turn about to start (call before launching the CLI for the turn). Tools and connections
    /// outside the plan are neither listed nor executable; grants follow <see cref="AgentTurnPlan.AllowedConnectionIds"/>.
    /// </summary>
    Task<AgentMcpChannelStatus> UpdateTurnAsync(AgentMcpChannelHandle handle, AgentTurnPlan plan,
        AgentProviderPermissions permissions, CancellationToken cancellationToken = default);

    /// <summary>Binds the immutable workspace snapshot captured by the originating chat turn.</summary>
    Task<AgentMcpChannelStatus> UpdateTurnAsync(AgentMcpChannelHandle handle, AgentTurnPlan plan,
        AgentProviderPermissions permissions, AgentWorkspaceContext? workspaceContext,
        CancellationToken cancellationToken = default) =>
        UpdateTurnAsync(handle, plan, permissions, cancellationToken);

    /// <summary>Revokes the channel (durably) and forgets the scope. Idempotent.</summary>
    Task CloseSessionAsync(AgentMcpChannelHandle handle, CancellationToken cancellationToken = default);
}
