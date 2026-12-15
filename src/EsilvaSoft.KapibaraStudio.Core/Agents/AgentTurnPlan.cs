namespace EsilvaSoft.KapibaraStudio.Core.Agents;

/// <summary>
/// Effective, immutable decision for one turn, produced only by the Application <c>AgentModePolicy</c>. Adapters apply
/// it literally (e.g. Claude Code <c>--tools</c>, <c>ask</c>/<c>deny</c> rules, <c>--mcp-config</c>,
/// <c>--permission-prompt-tool</c>); they never widen it. The CLI permission mode stays <c>default</c> in every mode.
/// <see cref="ProductTools"/> are registry names without the MCP server prefix. MongoDB write tools never appear.
/// </summary>
public sealed record AgentTurnPlan(
    AgentOperationMode Mode,
    IReadOnlyList<string> NativeTools,
    IReadOnlyList<string> NativeAskRules,
    IReadOnlyList<string> NativeDenyRules,
    IReadOnlyList<string> ProductTools,
    AgentProposalHandling ProposalHandling,
    bool RequiresPermissionPromptTool,
    AgentConfirmationCategories ConfirmationCategories,
    AgentTurnBlockReason BlockReason = AgentTurnBlockReason.None)
{
    /// <summary>Connection IDs the product tools may touch; null means every registered connection.</summary>
    public IReadOnlyList<Guid>? AllowedConnectionIds { get; init; }

    /// <summary>
    /// Safe, stable codes explaining capabilities the plan had to drop (e.g. <c>ProductToolsUnavailableOnPlatform</c>),
    /// for a visible state in the UI. Never contains paths or user text.
    /// </summary>
    public IReadOnlyList<string> Notices { get; init; } = [];

    public bool IsBlocked => BlockReason != AgentTurnBlockReason.None;

    /// <summary>A plan that sends nothing and exposes nothing.</summary>
    public static AgentTurnPlan Blocked(AgentOperationMode mode, AgentTurnBlockReason reason) =>
        new(mode, [], [], [], [], AgentProposalHandling.Disabled, false, AgentConfirmationCategories.None, reason);
}
