namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;

public sealed record AgentPlanSnapshotCaseResult(string Id, string Mode, string ProviderId, string? BlockReason,
    string[] NativeTools, string[] ProductTools, string[] NativeAskRules, string[] NativeDenyRules,
    string ProposalHandling, bool RequiresPermissionPromptTool, string ConfirmationCategories,
    string AllowedConnectionScope, int AllowedConnectionCount, string[] Notices);
