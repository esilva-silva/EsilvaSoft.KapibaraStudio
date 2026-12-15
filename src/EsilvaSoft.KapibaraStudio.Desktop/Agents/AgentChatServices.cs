using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.Desktop.Agents;


/// <summary>Services consumed by the chat. Every member is optional: missing pieces make the feature unavailable.</summary>
/// <remarks>
/// ADR-056 (P7-CLP-5): the init-only members are the persistent conversations and permissions (LiteDB owner), the
/// per-session MCP channel facts, the Desktop ports (proposal store, inline confirmations) and the automatic
/// availability check. Each one is optional: without it the corresponding feature shows its unavailable state
/// (e.g. without <see cref="Permissions"/> nothing can be sent to an external provider, since consent cannot be read).
/// <see cref="ContextProvider"/> is no longer used by the global panel (context now travels as chips resolved by
/// <see cref="AgentAttachmentResolver"/>); it stays for source compatibility.
/// </remarks>
public sealed record AgentChatServices(
    IAgentRuntime? Runtime,
    IAgentProviderCatalog? Catalog,
    IAgentContextProvider? ContextProvider,
    IAgentApprovalDetailsSource? ApprovalDetails = null,
    IAgentApiKeyStore? Credentials = null,
    TimeProvider? Time = null,
    IAgentAccountManager? AccountManager = null)
{
    public ICopilotCliConfiguration? CopilotCliConfiguration { get; init; }
    public static AgentChatServices Unavailable { get; } = new(null, null, null);

    public IAgentBoundedFileReader? FileReader { get; init; }
    public IAgentWorkspacePathProbe? PathProbe { get; init; }
    public IAgentWorkspaceFileCatalog? FileCatalog { get; init; }

    /// <summary>Workspace-global conversations; null = nothing is persisted (visible notice).</summary>
    public IAgentConversationRepository? Conversations { get; init; }

    /// <summary>Persistent permissions per provider; null = no consent can exist.</summary>
    public IAgentProviderPermissionsRepository? Permissions { get; init; }

    /// <summary>Per-session MCP channel facts (<see cref="IAgentMcpChannelProvisioner.ProductToolsAvailable"/>).</summary>
    public IAgentMcpChannelProvisioner? McpChannels { get; init; }

    /// <summary>Edit proposals registered by <c>propose_file_edit</c>.</summary>
    public AgentEditProposalStore? Proposals { get; init; }

    /// <summary>Inline confirmation cards of <c>AskConfirmations</c>.</summary>
    public DesktopAgentToolConfirmationPrompt? Confirmations { get; init; }

    /// <summary>Automatic availability check (cache, single flight, timeout).</summary>
    public AgentProviderAvailabilityService? Availability { get; init; }

    /// <summary>CLI presentation metadata and workspace scope previews; account operations stay in Application.</summary>
    public IAgentCliAccountPresentation? CliPresentation { get; init; }

    public IAgentCliAccountPresentation? CliAccountPresentation => CliPresentation ?? AccountManager as IAgentCliAccountPresentation;

    public bool IsComplete => Runtime is not null && Catalog is not null;

    public TimeProvider Clock => Time ?? TimeProvider.System;
}
