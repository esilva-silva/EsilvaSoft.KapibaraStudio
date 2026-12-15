using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Desktop.Agents;

namespace EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

/// <summary>
/// Inline confirmation of one tool call (modo Solicitar confirmações). The exact input is shown as data in code font;
/// "Rejeitar" is the safe action. Session approval is offered only for read-only operations and binds exact arguments
/// to the in-memory session. The registry deadline cancels the token: the card then shows "expirada" and rejects.
/// Runtime only: never persisted.
/// </summary>
public sealed partial class AgentToolConfirmationCardItem : AgentChatItemViewModel
{
    private const string McpPrefix = "mcp__" + McpServerLaunchSpec.DefaultServerName + "__";
    private readonly TaskCompletionSource<AgentToolConfirmationDecision> _decision =
        new(TaskCreationOptions.RunContinuationsAsynchronously);

    public AgentToolConfirmationCardItem(AgentToolConfirmationRequest request, CancellationToken deadline)
    {
        ArgumentNullException.ThrowIfNull(request);
        Request = request;
        ToolLabel = DisplayToolName(request.ToolName);
        // The approval applies to this exact invocation. Keep the complete serialized arguments available in the
        // read-only, internally scrollable text box; silently truncating them would hide data the user is approving.
        InputText = request.InputJson ?? "";
        if (deadline.CanBeCanceled)
        {
            deadline.Register(() =>
            {
                if (_decision.TrySetResult(AgentToolConfirmationDecision.Rejected))
                {
                    AgentUiDispatch.Post(() => State = AgentToolConfirmationState.Expired);
                }
            });
        }
    }

    public AgentToolConfirmationRequest Request { get; }

    public Guid ConversationId => Request.ConversationId;

    public string ToolLabel { get; }

    public string Title => Text.Format("agentConfirmTitle", ToolLabel);

    public string InputText { get; }

    public bool HasInput => InputText.Length > 0;

    public bool CanApproveThisSession =>
        Request.ProviderId != AgentProviderIds.GitHubCopilotSubscription &&
        Request.Category is AgentConfirmationCategories.MongoMetadataRead or
            AgentConfirmationCategories.WorkspaceContextRead or AgentConfirmationCategories.NativeFileRead;

    public string CategoryText => Text.Resolve(Request.Category switch
    {
        AgentConfirmationCategories.MongoMetadataRead => "agentConfirmCategoryMongo",
        AgentConfirmationCategories.MongoDocumentRead => "agentConfirmCategoryMongoDocuments",
        AgentConfirmationCategories.WorkspaceContextRead => "agentConfirmCategoryWorkspace",
        AgentConfirmationCategories.NativeFileRead => "agentConfirmCategoryFile",
        AgentConfirmationCategories.NativeCommand => "agentConfirmCategoryCommand",
        AgentConfirmationCategories.NativeFileWrite => "agentConfirmCategoryWrite",
        AgentConfirmationCategories.NativeNetwork => "agentConfirmCategoryNetwork",
        AgentConfirmationCategories.EditProposal => "agentConfirmCategoryProposal",
        _ => "agentConfirmCategoryOther",
    });

    public Task<AgentToolConfirmationDecision> Decision => _decision.Task;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsPending), nameof(StatusText))]
    [NotifyCanExecuteChangedFor(nameof(ApproveOnceCommand), nameof(ApproveThisSessionCommand), nameof(RejectCommand))]
    private AgentToolConfirmationState _state;

    public bool IsPending => State == AgentToolConfirmationState.Pending;

    public string StatusText => Text.Resolve(State switch
    {
        AgentToolConfirmationState.Pending => "agentConfirmPending",
        AgentToolConfirmationState.ApprovedOnce => "agentConfirmApproved",
        AgentToolConfirmationState.ApprovedThisSession => "agentConfirmApprovedSession",
        AgentToolConfirmationState.Rejected => "agentConfirmRejected",
        _ => "agentConfirmExpired",
    });

    [RelayCommand(CanExecute = nameof(IsPending))]
    private void ApproveOnce()
    {
        if (_decision.TrySetResult(AgentToolConfirmationDecision.ApprovedOnce))
        {
            State = AgentToolConfirmationState.ApprovedOnce;
        }
    }

    [RelayCommand(CanExecute = nameof(CanApproveThisSessionAndPending))]
    private void ApproveThisSession()
    {
        if (_decision.TrySetResult(AgentToolConfirmationDecision.ApprovedThisSession))
            State = AgentToolConfirmationState.ApprovedThisSession;
    }

    private bool CanApproveThisSessionAndPending() => IsPending && CanApproveThisSession;

    [RelayCommand(CanExecute = nameof(IsPending))]
    private void Reject()
    {
        if (_decision.TrySetResult(AgentToolConfirmationDecision.Rejected))
        {
            State = AgentToolConfirmationState.Rejected;
        }
    }

    /// <summary>Closes a pending card as rejected (turn ended, conversation deleted, panel disposed).</summary>
    internal void Close()
    {
        if (_decision.TrySetResult(AgentToolConfirmationDecision.Rejected))
        {
            State = AgentToolConfirmationState.Expired;
        }
    }

    /// <summary>"list_connections" for "mcp__kapibarastudio__list_connections"; native names are kept.</summary>
    public static string DisplayToolName(string? toolName) =>
        string.IsNullOrWhiteSpace(toolName) ? "?"
        : toolName.StartsWith(McpPrefix, StringComparison.Ordinal) ? toolName[McpPrefix.Length..]
        : toolName;
}
