using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Desktop.Agents;

namespace EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

/// <summary>Card of a registry write approval (lote 10); the decision happens in the approval dialog.</summary>
public sealed partial class AgentApprovalCardItem : AgentChatItemViewModel
{
    public AgentApprovalCardItem(AgentApprovalViewModel approval) => Approval = approval;

    public AgentApprovalViewModel Approval { get; }

    public string Title { get; } = Text.Resolve("agentApprovalCardTitle");

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StatusText), nameof(IsPending))]
    private AgentApprovalCardState _state;

    public bool IsPending => State == AgentApprovalCardState.Pending;

    public string StatusText => Text.Resolve(State switch
    {
        AgentApprovalCardState.Pending => "agentApprovalPending",
        AgentApprovalCardState.Granted => "agentApprovalGranted",
        AgentApprovalCardState.Denied => "agentApprovalDenied",
        AgentApprovalCardState.Expired => "agentApprovalExpiredCard",
        _ => "agentApprovalCancelledCard",
    });

    public string ReviewLabel { get; } = Text.Resolve("agentApprovalReview");
}
