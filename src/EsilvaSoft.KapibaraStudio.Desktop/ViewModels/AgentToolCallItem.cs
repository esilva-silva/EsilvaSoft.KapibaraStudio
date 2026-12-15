using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Desktop.Agents;

namespace EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

public sealed partial class AgentToolCallItem : AgentChatItemViewModel
{
    private long? _startedTimestamp;

    public AgentToolCallItem(AgentToolCallId callId, string? toolName, AgentDataDestinationKind? destination = null,
        AgentToolOrigin? origin = null, string? observedBy = null)
    {
        CallId = callId;
        ToolName = string.IsNullOrWhiteSpace(toolName) ? null : toolName;
        ToolLabel = ToolName is null ? Text.Resolve("agentToolUnknown") : AgentToolConfirmationCardItem.DisplayToolName(ToolName);
        Destination = destination;
        Origin = origin;
        ObservedBy = observedBy;
    }

    /// <summary>Restores a persisted tool summary (name and outcome only).</summary>
    internal static AgentToolCallItem Restored(string? toolName, AgentToolResultStatus? outcome)
    {
        var item = new AgentToolCallItem(AgentToolCallId.New(), toolName);
        item.State = outcome switch
        {
            AgentToolResultStatus.Succeeded => AgentToolCallState.Succeeded,
            AgentToolResultStatus.Denied => AgentToolCallState.Denied,
            AgentToolResultStatus.Cancelled => AgentToolCallState.Cancelled,
            AgentToolResultStatus.OutcomeUnknown => AgentToolCallState.OutcomeUnknown,
            null => AgentToolCallState.OutcomeUnknown,
            _ => AgentToolCallState.Failed,
        };
        return item;
    }

    /// <summary>Who ran the call, as published by the runtime (never inferred from provider output).</summary>
    public AgentToolOrigin? Origin { get; }

    /// <summary>Name of the executor of a provider-native tool (e.g. the official CLI), supplied by the host.</summary>
    public string? ObservedBy { get; }

    /// <summary>Native tool of the provider (display only): ran outside the registry, with no product approval.</summary>
    public bool IsProviderObserved => Origin == AgentToolOrigin.ProviderObserved;

    public string OriginText => Origin switch
    {
        AgentToolOrigin.ProviderObserved => Text.Format("agentToolOriginObserved",
            string.IsNullOrWhiteSpace(ObservedBy) ? Text.Resolve("agentToolOriginProvider") : ObservedBy, Branding.ProductName),
        AgentToolOrigin.Registry => Text.Format("agentToolOriginRegistry", Branding.ProductName),
        _ => "",
    };

    public bool HasOriginText => OriginText.Length > 0;

    /// <summary>Sanitized output destination published by the runtime (Local/External); null when not reported.</summary>
    public AgentDataDestinationKind? Destination { get; }

    public string DestinationText => Destination switch
    {
        AgentDataDestinationKind.Local => Text.Format("agentToolDestination", Text.Resolve("agentDestinationLocal")),
        AgentDataDestinationKind.External => Text.Format("agentToolDestination", Text.Resolve("agentDestinationExternal")),
        _ => "",
    };

    public AgentToolCallId CallId { get; }

    /// <summary>Canonical name published by the runtime (persisted); raw model text is never echoed.</summary>
    public string? ToolName { get; }

    public string ToolLabel { get; }

    public string Title => Text.Format(IsProviderObserved ? "agentToolNativeCard" : "agentToolCard", ToolLabel);

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StatusText), nameof(IsError), nameof(IsTerminal), nameof(IsUncertain), nameof(CanReviewPermissions))]
    private AgentToolCallState _state;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StatusText))]
    private long? _durationMilliseconds;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StatusText), nameof(CanReviewPermissions))]
    private string? _errorCode;

    public bool IsError => State is AgentToolCallState.Failed or AgentToolCallState.Denied or AgentToolCallState.OutcomeUnknown;

    public bool IsUncertain => State == AgentToolCallState.OutcomeUnknown;

    /// <summary>Permission denials can be corrected in the provider's persistent permissions window.</summary>
    public bool CanReviewPermissions => State == AgentToolCallState.Denied &&
        ErrorCode is "PermissionDenied" or "PermissionMissing";

    public bool IsTerminal => State is not (AgentToolCallState.Requested or AgentToolCallState.Running);

    internal void RefreshLocalizedText()
    {
        OnPropertyChanged(nameof(Title));
        OnPropertyChanged(nameof(OriginText));
        OnPropertyChanged(nameof(DestinationText));
        OnPropertyChanged(nameof(StatusText));
    }

    /// <summary>Outcome persisted with the conversation (name and outcome only).</summary>
    public AgentToolResultStatus PersistedOutcome => State switch
    {
        AgentToolCallState.Succeeded => AgentToolResultStatus.Succeeded,
        AgentToolCallState.Denied => AgentToolResultStatus.Denied,
        AgentToolCallState.Cancelled => AgentToolResultStatus.Cancelled,
        AgentToolCallState.Failed => AgentToolResultStatus.Failed,
        _ => AgentToolResultStatus.OutcomeUnknown,
    };

    public string StatusText
    {
        get
        {
            var status = Text.Resolve(State switch
            {
                AgentToolCallState.Requested => "agentToolRequested",
                AgentToolCallState.Running => "agentToolRunning",
                AgentToolCallState.Succeeded => "agentToolSucceeded",
                AgentToolCallState.Failed => "agentToolFailed",
                AgentToolCallState.Denied => "agentToolDenied",
                AgentToolCallState.Cancelled => "agentToolCancelled",
                _ => "agentToolOutcomeUnknown",
            });
            if (DurationMilliseconds is { } duration)
            {
                status = Text.Format("agentToolStatusLine", status, Text.Format("agentToolDuration", duration));
            }

            return ErrorCode is { Length: > 0 } code
                ? Text.Format("agentToolStatusLine", status, Text.HasTranslation(AgentChatViewModel.ErrorCodePrefix + code)
                    ? Text.Resolve(AgentChatViewModel.ErrorCodePrefix + code)
                    : Text.Format("agentToolCode", code))
                : status;
        }
    }

    internal void MarkStarted(long timestamp)
    {
        _startedTimestamp = timestamp;
        State = AgentToolCallState.Running;
    }

    internal void Complete(AgentToolCallState state, string? errorCode, TimeProvider clock)
    {
        if (_startedTimestamp is { } started)
        {
            DurationMilliseconds = (long)clock.GetElapsedTime(started).TotalMilliseconds;
        }

        ErrorCode = errorCode;
        State = state;
    }
}
