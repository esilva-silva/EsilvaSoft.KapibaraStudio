using System.Collections.Concurrent;
using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;


/// <summary>Read side of the per-session channel scopes, consumed by the registry and the broker.</summary>
public interface IAgentMcpSessionScopes
{
    /// <summary>Scope of an authenticated principal, or null when the principal is not a per-session channel.</summary>
    AgentMcpSessionScope? FindByPrincipal(Guid principalId);

    /// <summary>Scope of an enrolled channel, or null when the channel is not a per-session channel.</summary>
    AgentMcpSessionScope? FindByChannel(Guid channelId);

    /// <summary>Channels that still have a scope (open or tombstoned) in this process; everything else is an orphan.</summary>
    IReadOnlyCollection<Guid> ChannelIds { get; }
}
