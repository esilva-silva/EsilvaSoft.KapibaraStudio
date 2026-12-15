using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Desktop.Agents;

namespace EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

internal sealed class AgentChatTurnEvents(
    AgentChatViewModel host,
    AgentChatServices services,
    AgentChatTurnSessions sessions,
    Action<string> notify,
    Action requestPermissions,
    Action<AgentApprovalViewModel> requestApproval,
    Func<string, string?> observedToolExecutor,
    Func<string?, string> safeCode,
    Func<string?, string?> safeCodeOrNull,
    Func<Task<AgentProviderAvailability>, Task> observeAvailabilityAsync)
{
    internal void Apply(AgentChatTurnRun run, AgentEvent item)
    {
        switch (item.Kind)
        {
            case AgentEventKind.ReasoningStarted:
                run.Reasoning = new AgentReasoningItem
                {
                    IsRetentionEligible = run.PersistReasoning && !run.HasCapturedDocumentTool,
                    RetentionExpiresAtUtc = run.PersistReasoning
                        ? services.Clock.GetUtcNow().AddDays(run.ReasoningRetentionDays)
                        : null,
                };
                run.Conversation.Items.Add(run.Reasoning);
                break;
            case AgentEventKind.ReasoningDelta when run.Reasoning is { } reasoning && !string.IsNullOrEmpty(item.Text):
                reasoning.Append(item.Text);
                break;
            case AgentEventKind.ReasoningCompleted when run.Reasoning is { } reasoning:
                reasoning.Complete(item.ReasoningTokens, item.ReasoningDurationMs, item.ReasoningTruncatedByBudget == true);
                run.Reasoning = null;
                break;
            case AgentEventKind.UsageUpdated when item.Usage is { } usage:
                if (run.Conversation.UsageTurns.TryGetValue(run.TurnId, out var accumulator))
                    accumulator.Observe(usage, item.TimestampUtc);
                if (ReferenceEquals(host.ActiveConversation, run.Conversation)) notify(nameof(host.UsageDetails));
                break;
            case AgentEventKind.TaskStarted:
            case AgentEventKind.TaskProgress:
                RefreshRunningState(run);
                break;
            case AgentEventKind.MessageStarted when item.MessageId is { } id:
                if (run.Reasoning is { } activeReasoning) activeReasoning.IsExpanded = false;
                GetOrAddMessage(run, id);
                break;
            case AgentEventKind.MessageDelta when item.MessageId is { } id && !string.IsNullOrEmpty(item.Text):
                // Streaming text is data only: appended, never interpreted as a command or an approval.
                GetOrAddMessage(run, id).Append(item.Text);
                break;
            case AgentEventKind.MessageCompleted when item.MessageId is { } id:
                if (run.Messages.TryGetValue(id, out var message))
                {
                    message.IsStreaming = false;
                }

                break;
            case AgentEventKind.ToolRequested when item.ToolCallId is { } callId:
                if (run.Reasoning is { } toolReasoning) toolReasoning.IsExpanded = false;
                if (item.ToolName is "get_query_results" or "get_query_diagnostics")
                {
                    run.HasCapturedDocumentTool = true;
                    foreach (var reasoningRow in run.Conversation.Items.OfType<AgentReasoningItem>())
                        reasoningRow.IsRetentionEligible = false;
                }
                if (!run.Tools.ContainsKey(callId))
                {
                    var tool = new AgentToolCallItem(callId, item.ToolName, item.ToolDestination, item.ToolOrigin,
                        item.ToolOrigin == AgentToolOrigin.ProviderObserved ? observedToolExecutor(run.ProviderId) : null);
                    run.Tools.Add(callId, tool);
                    run.Conversation.Items.Add(tool);
                }

                RefreshRunningState(run);
                break;
            case AgentEventKind.ToolStarted when item.ToolCallId is { } callId:
                if (run.Tools.TryGetValue(callId, out var started) && !started.IsTerminal)
                {
                    started.MarkStarted(services.Clock.GetTimestamp());
                }

                break;
            case AgentEventKind.ToolCompleted or AgentEventKind.ToolFailed when item.ToolCallId is { } callId:
                if (run.Tools.TryGetValue(callId, out var finished) && !finished.IsTerminal)
                {
                    finished.Complete(MapToolState(item), safeCodeOrNull(item.ErrorCode), services.Clock);
                    if (finished.CanReviewPermissions)
                    {
                        requestPermissions();
                    }
                }

                RefreshRunningState(run);
                break;
            case AgentEventKind.ApprovalRequested when item.ApprovalId is { } approvalId:
                RequestApproval(run, approvalId, item.ApprovalExpiresAtUtc);
                break;
            case AgentEventKind.ApprovalGranted or AgentEventKind.ApprovalDenied when item.ApprovalId is { } approvalId:
                if (run.Approvals.TryGetValue(approvalId, out var card))
                {
                    card.Approval.CloseByRuntime(item.Kind == AgentEventKind.ApprovalGranted
                        ? AgentApprovalOutcome.Granted : AgentApprovalOutcome.Denied, safeCodeOrNull(item.ErrorCode));
                }

                RefreshRunningState(run);
                break;
            case AgentEventKind.AgentError:
                run.ErrorCode = safeCode(item.ErrorCode);
                if (IsAuthenticationFailure(run.ErrorCode) && services.Availability is { } availability)
                {
                    // Revalidate the account after the failed turn so the panel can offer the official sign-in action.
                    // The failed turn is never replayed and no tools are repeated.
                    _ = observeAvailabilityAsync(availability.CheckAsync(run.ProviderId, force: true));
                }
                break;
            case AgentEventKind.TaskCompleted:
                Finish(run, item.Outcome ?? AgentTurnOutcome.OutcomeUnknown);
                break;
            case AgentEventKind.SessionCompleted:
                sessions.ForgetSession(run.Conversation);
                break;
        }
        if (ReferenceEquals(host.ActiveConversation, run.Conversation)) notify(nameof(host.ShowStatusLine));
    }

    private static bool IsAuthenticationFailure(string? code) => code is
        "CopilotNotLoggedIn" or "CopilotNonSubscriptionAuth" or "ClaudeCodeNotLoggedIn" or
        "ClaudeCodeNonSubscriptionAuth" or "ClaudeCodeAuthenticationFailed";

    private static AgentChatMessageItem GetOrAddMessage(AgentChatTurnRun run, AgentMessageId id)
    {
        if (!run.Messages.TryGetValue(id, out var message))
        {
            message = new AgentChatMessageItem(AgentChatRole.Agent, "", id);
            run.Messages.Add(id, message);
            run.Conversation.Items.Add(message);
        }

        return message;
    }

    private static AgentToolCallState MapToolState(AgentEvent item) => item.Kind == AgentEventKind.ToolCompleted
        ? AgentToolCallState.Succeeded
        : item.ToolStatus switch
        {
            AgentToolResultStatus.Denied => AgentToolCallState.Denied,
            AgentToolResultStatus.Cancelled => AgentToolCallState.Cancelled,
            AgentToolResultStatus.OutcomeUnknown => AgentToolCallState.OutcomeUnknown,
            AgentToolResultStatus.Succeeded => AgentToolCallState.Succeeded,
            _ => AgentToolCallState.Failed,
        };

    internal void RefreshRunningState(AgentChatTurnRun run)
    {
        if (!ReferenceEquals(run.Conversation.Turn, run) || run.Conversation.TurnState == AgentChatState.Cancelling)
        {
            return;
        }

        var state = run.Approvals.Values.Any(static card => card.IsPending) ? AgentChatState.WaitingApproval
            : run.Tools.Values.Any(static tool => !tool.IsTerminal) ? AgentChatState.WaitingTool
            : AgentChatState.Generating;
        run.Conversation.TurnState = state;
        if (ReferenceEquals(host.ActiveConversation, run.Conversation)) host.State = state;
    }

    private void RequestApproval(AgentChatTurnRun run, AgentApprovalId approvalId, DateTimeOffset? runtimeExpiresAtUtc)
    {
        if (run.SessionId is not { } sessionId || run.Approvals.ContainsKey(approvalId))
        {
            return;
        }

        var approval = new AgentApprovalViewModel(services.Runtime!, sessionId, run.TurnId, approvalId,
            services.ApprovalDetails, services.Clock, runtimeExpiresAtUtc);
        var card = new AgentApprovalCardItem(approval);
        approval.Settled += (_, state) =>
        {
            card.State = state;
            RefreshRunningState(run);
        };
        run.Approvals.Add(approvalId, card);
        run.Conversation.Items.Add(card);
        RefreshRunningState(run);
        _ = approval.LoadAsync(run.Cancellation.Token);
        requestApproval(approval);
    }

    internal void Finish(AgentChatTurnRun run, AgentTurnOutcome outcome)
    {
        if (run.Conversation.UsageTurns.TryGetValue(run.TurnId, out var usage)) usage.Finish(outcome);
        if (ReferenceEquals(host.ActiveConversation, run.Conversation)) notify(nameof(host.UsageDetails));
        foreach (var message in run.Messages.Values)
        {
            message.IsStreaming = false;
        }

        foreach (var card in run.Approvals.Values.Where(static card => card.IsPending))
        {
            card.Approval.CloseByRuntime(AgentApprovalOutcome.Denied, "ApprovalCancelled");
        }

        var state = outcome switch
        {
            AgentTurnOutcome.Completed => AgentChatState.Completed,
            AgentTurnOutcome.Cancelled => AgentChatState.Cancelled,
            AgentTurnOutcome.TimedOut => AgentChatState.TimedOut,
            AgentTurnOutcome.Failed => AgentChatState.Failed,
            _ => AgentChatState.OutcomeUnknown,
        };
        if (outcome == AgentTurnOutcome.Completed && run.LocalQuestion is { } question &&
            run.Messages.Values.LastOrDefault() is { Content.Length: > 0 } answer)
        {
            var history = run.Conversation.LocalHistory;
            history.Add(new(question, answer.Content));
            if (history.Count > 16) history.RemoveAt(0);
        }
        run.Conversation.TurnState = state;
        run.Conversation.TurnDetail = run.ErrorCode;
        if (ReferenceEquals(host.ActiveConversation, run.Conversation)) { host.StatusDetail = run.ErrorCode; host.State = state; }
    }
}
