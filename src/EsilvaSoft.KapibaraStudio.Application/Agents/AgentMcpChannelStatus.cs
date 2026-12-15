using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;

/// <summary>Why a per-session MCP channel could not be provided. Codes are safe to show and never carry paths.</summary>
public enum AgentMcpChannelStatus
{
    Ready = 0,

    /// <summary>The platform has no transport proof store for the proxy (today: Linux). A platform fact, not a failure.</summary>
    UnavailableOnPlatform = 1,

    /// <summary>The registry composition releases no product tool (stage <c>None</c>).</summary>
    ToolsNotReleased = 2,

    /// <summary>The MCP proxy executable is not next to the application.</summary>
    ServerExecutableMissing = 3,

    /// <summary>The local broker could not be started (endpoint busy, IO failure).</summary>
    BrokerUnavailable = 4,

    /// <summary>Channel enrollment or its proof in the OS store failed.</summary>
    EnrollmentFailed = 5,

    /// <summary>The channel policy could not be written; the channel was revoked.</summary>
    PolicyUnavailable = 6,

    /// <summary>Unknown or already closed session handle.</summary>
    UnknownSession = 7,

    /// <summary>A tool required by this turn is not published by the registry/broker; no process should start.</summary>
    RequiredToolUnavailable = 8,
}
