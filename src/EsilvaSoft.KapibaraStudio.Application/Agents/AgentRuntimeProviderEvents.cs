using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;

/// <summary>
/// Normaliza eventos do provedor. Observações de ferramentas nativas servem apenas para exibição.
/// Pedidos de execução ou aprovação passam pelos validadores do runtime.
/// </summary>
internal sealed class AgentRuntimeProviderEvents(
    AgentRuntimeOptions options,
    Func<string, bool> isRegistryTool,
    Func<AgentRuntimeSessionState, AgentRuntimeTurnState, AgentProviderEvent, Task<bool>> handleToolRequestAsync,
    Func<AgentRuntimeSessionState, AgentRuntimeTurnState, AgentProviderEvent, Task<bool>> handleApprovalRequestAsync,
    Func<string?, string?> safeCode)
{
    internal async Task<bool> HandleProviderEventAsync(AgentRuntimeSessionState session, AgentRuntimeTurnState turn, AgentProviderEvent item)
    {
        if (item.MessageId is { IsValid: false } || item.ToolCallId is { IsValid: false } || item.ApprovalId is { IsValid: false })
        {
            turn.Fail("ProviderProtocolViolation");
            return false;
        }

        switch (item.Kind)
        {
            case AgentEventKind.ReasoningStarted or AgentEventKind.ReasoningDelta or AgentEventKind.ReasoningCompleted:
                if (!session.SupportsReasoning) return true;
                if (item.Text is { Length: > 262_144 } || item.ReasoningTokens is < 0
                    || item.ReasoningDurationMs is < 0 || item.ReasoningOutcome is { } outcome && !Enum.IsDefined(outcome))
                {
                    turn.Fail("ProviderProtocolViolation");
                    return false;
                }
                var published = await PublishFlowAsync(turn, sequence => turn.Create(sequence, item.Kind, item.Text,
                    outcome: item.ReasoningOutcome) with
                {
                    ReasoningTokens = item.ReasoningTokens,
                    ReasoningDurationMs = item.ReasoningDurationMs,
                    ReasoningTruncatedByBudget = item.ReasoningTruncatedByBudget,
                }, null, null).ConfigureAwait(false);
                if (published)
                {
                    lock (turn.Gate)
                    {
                        if (!turn.Finalizing)
                        {
                            if (item.Kind == AgentEventKind.ReasoningStarted) turn.ReasoningOpen = true;
                            else if (item.Kind == AgentEventKind.ReasoningCompleted) turn.ReasoningOpen = false;
                        }
                    }
                }
                return published;
            case AgentEventKind.UsageUpdated:
                // Display-only data. Invalid, duplicate and older observations neither end a turn nor grant access.
                if (item.Usage is not { IsWellFormed: true } usage) return true;
                var usageKey = $"{usage.Scope}:{usage.ObservationId}";
                if (turn.UsageRevisions.TryGetValue(usageKey, out var revision) && revision >= usage.Revision) return true;
                if (turn.UsageRevisions.Count >= 1024 && !turn.UsageRevisions.ContainsKey(usageKey)) return true;
                turn.UsageRevisions[usageKey] = usage.Revision;
                return await PublishFlowAsync(turn, sequence => turn.Create(sequence, AgentEventKind.UsageUpdated) with { Usage = usage },
                    null, null).ConfigureAwait(false);
            case AgentEventKind.MessageStarted:
                return await StartMessageAsync(turn, item).ConfigureAwait(false);
            case AgentEventKind.MessageDelta:
                return await PublishDeltaAsync(turn, item).ConfigureAwait(false);
            case AgentEventKind.MessageCompleted:
                return await CompleteMessageAsync(turn, item).ConfigureAwait(false);
            case AgentEventKind.ToolRequested:
                return await handleToolRequestAsync(session, turn, item).ConfigureAwait(false);
            case AgentEventKind.ApprovalRequested:
                return await handleApprovalRequestAsync(session, turn, item).ConfigureAwait(false);
            case AgentEventKind.ToolStarted or AgentEventKind.ToolCompleted or AgentEventKind.ToolFailed:
                // Display-only observation of a provider-native tool, when the session declared it; otherwise discarded.
                // Never touches registry calls, so a tool already executed by the broker is never executed again.
                ObserveProviderTool(session, turn, item);
                return true;
            case AgentEventKind.TaskStarted or AgentEventKind.TaskProgress or AgentEventKind.TaskCompleted or
                AgentEventKind.SessionStarted or AgentEventKind.SessionCompleted:
                // Lifecycle and terminals are published by the runtime alone; adapter observations are discarded, so
                // a tool already executed by the broker is never executed again because the provider reported it.
                return true;
            case AgentEventKind.AgentError:
                // A typed code declared by the adapter guides the user; free text never passes.
                var code = item.Text is { } declared && session.ProviderErrorCodes.Contains(declared) ? declared : "ProviderError";
                var detail = session.ProviderId == LocalAgentProvider.Id && code == "InvalidToolCallFormat" &&
                    item.ToolCallRejection is { } rejection && Enum.IsDefined(rejection) ? rejection : (LocalToolCallRejection?)null;
                turn.Fail(code, detail);
                return false;
            default:
                // Approval grants/denials never come from the model; change proposals are disabled in this baseline.
                turn.Fail("ProviderProtocolViolation");
                return false;
        }
    }

    /// <summary>
    /// Publishes a provider-native tool observation under a runtime-generated call ID with origin
    /// <see cref="AgentToolOrigin.ProviderObserved"/>. Discarded (without failing the turn) when the name was not declared
    /// by the session or is a registry tool, when the event carries arguments, content or other identifiers, when its ID
    /// belongs to a registry call, when it is a duplicate, orphan or late event, or beyond the per-turn cap. Only the
    /// name, the state and a safe code are published; it never enters the registry, approval or tool-result paths.
    /// </summary>
    private void ObserveProviderTool(AgentRuntimeSessionState session, AgentRuntimeTurnState turn, AgentProviderEvent item)
    {
        if (item.ToolCallId is not { } providerId || item.ToolName is not { } name ||
            !session.ObservableNativeTools.Contains(name) || item.ArgumentsJson is not null || item.ApprovalId is not null ||
            item.MessageId is not null ||
            (item.Text is not null && (item.Kind != AgentEventKind.ToolFailed || safeCode(item.Text) != item.Text)))
        {
            return;
        }

        try
        {
            if (isRegistryTool(name))
            {
                return;
            }
        }
        catch (Exception)
        {
            return;
        }

        lock (turn.Gate)
        {
            if (turn.Finalizing || turn.Tools.ContainsKey(providerId))
            {
                return;
            }

            if (item.Kind == AgentEventKind.ToolStarted)
            {
                if (turn.ObservedTools.ContainsKey(providerId) || turn.ObservedTools.Count >= options.MaxObservedToolsPerTurn)
                {
                    return;
                }

                var observed = new AgentRuntimeObservedToolState(AgentToolCallId.New(), name);
                turn.ObservedTools.Add(providerId, observed);
                // Control publications bounded by MaxObservedToolsPerTurn; the card appears and shows as running.
                turn.Queue.TryEnqueueControl(sequence => turn.Create(sequence, AgentEventKind.ToolRequested,
                    toolCallId: observed.PublishedId, toolName: observed.Name, observed: true));
                turn.Queue.TryEnqueueControl(sequence => turn.Create(sequence, AgentEventKind.ToolStarted,
                    toolCallId: observed.PublishedId, toolName: observed.Name, observed: true));
                return;
            }

            if (!turn.ObservedTools.TryGetValue(providerId, out var started) || started.Terminal ||
                !string.Equals(started.Name, name, StringComparison.Ordinal))
            {
                return; // Orphan, duplicate or renamed terminal: discarded.
            }

            started.Terminal = true;
            var succeeded = item.Kind == AgentEventKind.ToolCompleted;
            var code = succeeded ? null : item.Text ?? "ProviderToolFailed";
            turn.Queue.TryEnqueueControl(sequence => turn.Create(sequence, item.Kind, errorCode: code,
                toolCallId: started.PublishedId, toolName: started.Name,
                toolStatus: succeeded ? AgentToolResultStatus.Succeeded : AgentToolResultStatus.Failed, observed: true));
        }
    }

    private static string MessageKey(AgentProviderEvent item) => item.MessageId?.Value ?? string.Empty;

    private async Task<bool> StartMessageAsync(AgentRuntimeTurnState turn, AgentProviderEvent item)
    {
        var key = MessageKey(item);
        var message = new AgentRuntimeMessageState(AgentMessageId.New()) { Open = false };
        bool limitExceeded;
        lock (turn.Gate)
        {
            if (turn.Messages.ContainsKey(key))
            {
                return true; // Duplicate or late start cannot reopen a message.
            }

            limitExceeded = turn.Messages.Count >= options.MaxMessagesPerTurn;
            if (!limitExceeded)
            {
                turn.Messages.Add(key, message);
            }
        }

        if (limitExceeded)
        {
            turn.Fail("MessageLimitExceeded");
            return false;
        }

        var id = message.Id;
        if (!await PublishFlowAsync(turn, sequence => turn.Create(sequence, AgentEventKind.MessageStarted, messageId: id),
                null, null).ConfigureAwait(false))
        {
            return false;
        }

        lock (turn.Gate)
        {
            message.Open = true;
        }

        return true;
    }

    private async Task<bool> PublishDeltaAsync(AgentRuntimeTurnState turn, AgentProviderEvent item)
    {
        if (string.IsNullOrEmpty(item.Text))
        {
            return true;
        }

        AgentMessageId id;
        lock (turn.Gate)
        {
            if (!turn.Messages.TryGetValue(MessageKey(item), out var message) || !message.Open)
            {
                return true; // Late or orphan delta: discarded.
            }

            id = message.Id;
        }

        foreach (var chunk in SplitText(item.Text, options.MaxDeltaChars))
        {
            if (!await PublishFlowAsync(turn,
                    sequence => turn.Create(sequence, AgentEventKind.MessageDelta, chunk, messageId: id), chunk, id)
                .ConfigureAwait(false))
            {
                return false;
            }
        }

        return true;
    }

    private async Task<bool> CompleteMessageAsync(AgentRuntimeTurnState turn, AgentProviderEvent item)
    {
        AgentRuntimeMessageState? message;
        lock (turn.Gate)
        {
            if (!turn.Messages.TryGetValue(MessageKey(item), out message) || !message.Open)
            {
                return true; // Duplicate terminal: discarded.
            }
        }

        var id = message.Id;
        if (!await PublishFlowAsync(turn, sequence => turn.Create(sequence, AgentEventKind.MessageCompleted, messageId: id),
                null, null).ConfigureAwait(false))
        {
            return false;
        }

        lock (turn.Gate)
        {
            message.Open = false;
        }

        return true;
    }

    private async Task<bool> PublishFlowAsync(
        AgentRuntimeTurnState turn, Func<long, AgentEvent> create, string? text, AgentMessageId? coalesce)
    {
        AgentEventEnqueueResult result;
        try
        {
            result = await turn.Queue.EnqueueFlowAsync(create, text, coalesce, options.ConsumerTimeout, turn.Token)
                .ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            return false;
        }

        if (result == AgentEventEnqueueResult.ConsumerUnavailable)
        {
            turn.RequestCancel(AgentRuntimeTurnCancelReason.ConsumerUnavailable);
        }

        return result == AgentEventEnqueueResult.Accepted;
    }

    private static IEnumerable<string> SplitText(string text, int maxChars)
    {
        for (var offset = 0; offset < text.Length;)
        {
            var length = Math.Min(maxChars, text.Length - offset);
            if (offset + length < text.Length && char.IsHighSurrogate(text[offset + length - 1]))
            {
                length--;
            }

            yield return text.Substring(offset, length);
            offset += length;
        }
    }
}
