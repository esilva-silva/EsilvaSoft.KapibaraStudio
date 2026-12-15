namespace EsilvaSoft.KapibaraStudio.Infrastructure.Agents.OpenAi;


/// <summary>
/// Effective capabilities of the OpenAI API adapter: what the adapter implements, intersected with what the product
/// allows in this baseline. API Key does not provide ChatGPT/Codex subscription login; file editing, command
/// execution, sub-agents, MCP transport and reasoning content are never offered.
/// </summary>
public sealed record OpenAiAgentCapabilities(bool ToolCalling, OpenAiCapabilityEvidence Evidence)
{
    public bool Chat { get; } = true;
    public bool Streaming { get; } = true;

    /// <summary>Logical, in-memory session. No transcript is persisted.</summary>
    public bool Sessions { get; } = true;

    public bool ModelSelection { get; } = true;
    public bool UsesNetwork { get; } = true;
    public bool RequiresAccount { get; } = true;
    public bool ApiKeyAuthentication { get; } = true;
    public bool SubscriptionLogin { get; }
    public bool Mcp { get; }
    public bool FileEditing { get; }
    public bool CommandExecution { get; }
    public bool SubAgents { get; }
    public bool ThinkingSummary { get; }

    public static OpenAiAgentCapabilities None { get; } = new(false, OpenAiCapabilityEvidence.OfflineContract);
}
