using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;

/// <summary>Controla o despacho pelo registro e as respostas verificadas do broker.</summary>
internal sealed class AgentRuntimeToolDispatcher(
    AgentRuntimeOptions options,
    AgentRuntimeInteractionGuard guard,
    IAgentToolRegistry? toolRegistry,
    IAgentToolBindingProvider? toolBindings,
    IAgentPrincipalAuthority? principalAuthority,
    bool writeApprovalsBridged)
{
    private const string PermissionDeniedCode = "PermissionDenied";
    private const string BusyCode = "Busy";
    private const string ToolOutcomeUnknownCode = "ToolOutcomeUnknown";
    private const string RegistryOutcomeUnknownCode = "OutcomeUnknown";
    private const string AppliedAuditPendingCode = "AppliedAuditPending";
    private const string AppliedOutputWithheldCode = "AppliedOutputWithheld";

    internal async Task SubmitToolResultAsync(AgentToolResult result, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(result);
        AgentRuntimeInteractionGuard.ValidateSessionId(result.SessionId);
        if (!result.TurnId.IsValid || !result.ToolCallId.IsValid || !Enum.IsDefined(result.Status))
        {
            throw new AgentRuntimeException("InvalidToolResult", "Tool result identity is invalid.");
        }

        var session = guard.FindSession(result.SessionId);
        var turn = AgentRuntimeInteractionGuard.FindActiveTurn(session, result.TurnId, "UnknownToolCall", "Tool call is unavailable or already answered.");
        AgentRuntimeToolCallState tool;
        lock (turn.Gate)
        {
            // Runtime-dispatched calls are answered only by the registry path, never by an external submitter.
            if (turn.Finalizing || !turn.Tools.TryGetValue(result.ToolCallId, out var found) ||
                found.RuntimeDispatch || found.State != AgentRuntimeInteractionState.Pending)
            {
                throw new AgentRuntimeException("UnknownToolCall", "Tool call is unavailable or already answered.");
            }

            tool = found;
            tool.State = AgentRuntimeInteractionState.Submitting;
        }

        using var linked = CancellationTokenSource.CreateLinkedTokenSource(turn.Token, cancellationToken);
        // Before delivery nothing reached the provider, so a rejected or cancelled submission leaves the call
        // answerable (a forged result cannot consume the legitimate one). Once delivery starts it may be consumed.
        var delivering = false;
        try
        {
            if (!await guard.ValidateWithAuthorityAsync(authority => authority.ValidateToolResultAsync(result, linked.Token))
                    .ConfigureAwait(false))
            {
                linked.Token.ThrowIfCancellationRequested();
                throw new AgentRuntimeException("UntrustedToolResult", "Tool result was not verified by the broker.");
            }

            linked.Token.ThrowIfCancellationRequested();
            var tooLarge = result.Data is { } data && data.Length > options.MaxToolResultChars;
            var delivered = tooLarge
                ? result with { Status = AgentToolResultStatus.Failed, Data = null, ErrorCode = "ToolResultTooLarge", Truncated = false }
                : result;
            if (!PublishToolTerminal(turn, result.ToolCallId, delivered.Status,
                    tooLarge ? "ToolResultTooLarge" : SafeCode(delivered.ErrorCode)))
            {
                throw new AgentRuntimeException("UnknownToolCall", "Tool call is no longer active.");
            }

            delivering = true;
            // Never acquire a runtime lock while awaiting the provider: its stream may be waiting for this result.
            var delivery = turn.TryStartTracked(() => session.ProviderSession.SubmitToolResultAsync(delivered, linked.Token))
                ?? throw new AgentRuntimeException("UnknownToolCall", "Tool call is no longer active.");
            await delivery.ConfigureAwait(false);
            if (tooLarge)
            {
                // The provider was told the call failed, so the turn continues; the oversized data never left.
                throw new AgentRuntimeException("ToolResultTooLarge", "Tool result exceeds the runtime limit.");
            }
        }
        catch (AgentRuntimeException)
        {
            throw;
        }
        catch (OperationCanceledException) when (linked.IsCancellationRequested)
        {
            if (delivering && !turn.Token.IsCancellationRequested)
            {
                turn.Fail("ToolResultDeliveryFailed");
            }

            throw;
        }
        catch (Exception)
        {
            // The provider may or may not have consumed it; the turn cannot continue on an uncertain state.
            turn.Fail("ToolResultDeliveryFailed");
            throw new AgentRuntimeException("ToolResultDeliveryFailed", "Tool result delivery could not be confirmed.");
        }
        finally
        {
            lock (turn.Gate)
            {
                // Consumed once delivery started, even when uncertain: replay could duplicate a provider-side action.
                tool.State = delivering ? AgentRuntimeInteractionState.Answered : AgentRuntimeInteractionState.Pending;
            }
        }
    }

    internal async Task<bool> HandleToolRequestAsync(AgentRuntimeSessionState session, AgentRuntimeTurnState turn,
        AgentProviderEvent item, SemaphoreSlim globalToolSlots)
    {
        if (item.ToolCallId is not { } callId)
        {
            turn.Fail("ProviderProtocolViolation");
            return false;
        }

        var runtimeDispatch = toolRegistry is not null;
        lock (turn.Gate)
        {
            if (turn.Tools.ContainsKey(callId))
            {
                return true; // Duplicate request from the adapter: discarded, never dispatched twice.
            }
        }

        if (turn.MaximumToolCalls is { } maximumCalls && CountTools(turn) >= maximumCalls)
        {
            turn.Fail("ToolCallLimitExceeded");
            return false;
        }

        string? descriptorName = null;
        var isWrite = false;
        if (runtimeDispatch)
        {
            if (string.IsNullOrWhiteSpace(item.ToolName) || item.ToolName.Length > 96 ||
                (item.ArgumentsJson?.Length ?? 0) > options.MaxToolArgumentsChars)
            {
                turn.Fail("InvalidToolRequest");
                return false;
            }

            try
            {
                // Only a registry-known canonical name is ever published; raw model text is not echoed.
                var descriptor = session.ProviderId is AgentProviderIds.GitHubCopilotSubscription or "local"
                    ? toolRegistry!.FindInProcessDescriptor(session.ProviderId, item.ToolName)
                    : toolRegistry!.FindDescriptor(item.ToolName);
                descriptorName = descriptor?.Name;
                isWrite = descriptor is not null && descriptor.Risk != AgentToolRisk.ReadOnly;
            }
            catch (Exception)
            {
                descriptorName = null;
                isWrite = false;
            }
        }
        else if (!await guard.ValidateWithAuthorityAsync(authority =>
                     authority.ValidateToolRequestAsync(turn.SessionId, turn.TurnId, callId, turn.Token)).ConfigureAwait(false))
        {
            turn.Fail("UntrustedToolRequest");
            return false;
        }

        var tool = new AgentRuntimeToolCallState(descriptorName, runtimeDispatch, isWrite)
        {
            State = runtimeDispatch ? AgentRuntimeInteractionState.Dispatching : AgentRuntimeInteractionState.Pending,
        };
        lock (turn.Gate)
        {
            if (turn.Finalizing)
            {
                return false;
            }

            if (!turn.Tools.TryAdd(callId, tool))
            {
                return true;
            }

            // Registration, answerable state and publication are one step: a broker that learns the call ID out of
            // band cannot answer before the request exists, and its terminal can never precede the request event.
            // Calls use the captured turn budget; Copilot may explicitly opt out of a total-call limit.
            turn.Queue.TryEnqueueControl(sequence => turn.Create(sequence, AgentEventKind.ToolRequested,
                toolCallId: callId, toolName: descriptorName));
        }

        if (runtimeDispatch)
        {
            var name = item.ToolName!;
            var arguments = item.ArgumentsJson;
            // A budget only lowers what a handler sends; one outside the accepted range is dropped, never clamped up.
            var budget = item.ToolResultBudgetBytes is >= AgentInvocationContext.MinimumResultBudgetBytes
                and <= AgentInvocationContext.MaximumResultBudgetBytes ? item.ToolResultBudgetBytes : null;
            // Dispatch runs off the stream: the pump keeps reading while the registry executes.
            _ = turn.TryStartTracked(() => DispatchToolAsync(session, turn, callId, tool, name, arguments, globalToolSlots, budget));
        }

        return true;
    }

    private static int CountTools(AgentRuntimeTurnState turn)
    {
        lock (turn.Gate)
        {
            return turn.Tools.Count;
        }
    }

    private async Task DispatchToolAsync(
        AgentRuntimeSessionState session, AgentRuntimeTurnState turn, AgentToolCallId callId, AgentRuntimeToolCallState tool,
        string name, string? arguments, SemaphoreSlim globalToolSlots, int? resultBudgetBytes = null)
    {
        AgentToolResult result;
        var started = false;
        var sessionSlot = false;
        var globalSlot = false;
        AgentRuntimeWriteCallState? write = null;
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(turn.Token);
        // A write waits for a human. With the bridge, the approval re-arms this deadline around the wait (window + stop
        // grace) and again for execution, so before the approval starts only the intent + preflight budget applies
        // (ToolTimeout): the whole call stays within AgentRuntimeOptions.MaxToolCallDuration. Workspace file creation
        // uses the inline confirmation path, so it keeps the combined approval/execution budget even with this bridge. Without the bridge the
        // approval is not announced here, so the combined budget of contract 03 (approval window + execution) covers
        // it. Every phase stays bounded, and by the turn token.
        deadline.CancelAfter(!tool.IsWrite || writeApprovalsBridged && tool.DescriptorName != AgentToolRegistry.CreateWorkspaceFileToolName
            ? options.ToolTimeout
            : options.ToolTimeout + options.ApprovalTimeout);
        try
        {
            if (tool.DescriptorName is null)
            {
                result = ToolFailure(turn, callId, AgentToolResultStatus.Failed, "UnknownTool");
            }
            else if (tool.IsWrite && (write = TryEnterWrite(session, turn, callId, deadline)) is null)
            {
                // One write per session at a time; nothing was sent, so the provider may ask again later.
                result = ToolFailure(turn, callId, AgentToolResultStatus.Failed, BusyCode);
            }
            else
            {
                if (!tool.IsWrite)
                {
                    // A write waiting for a human holds no execution slot: reads in this or another session go on.
                    await session.ToolSlots.WaitAsync(deadline.Token).ConfigureAwait(false);
                    sessionSlot = true;
                    await globalToolSlots.WaitAsync(deadline.Token).ConfigureAwait(false);
                    globalSlot = true;
                }

                var binding = await toolBindings!.ResolveAsync(turn.SessionId, turn.TurnId, session.ProviderId,
                    tool.DescriptorName, deadline.Token).ConfigureAwait(false);
                var context = binding is null ? null : CreateInvocationContext(session, turn, binding, resultBudgetBytes);
                if (binding is null || context is null)
                {
                    result = ToolFailure(turn, callId, AgentToolResultStatus.Denied, PermissionDeniedCode);
                }
                else if (!MarkToolStarted(turn, callId))
                {
                    return;
                }
                else
                {
                    started = true;
                    var invocation = await toolRegistry!.InvokeAsync(binding.Principal, context, binding.Destination,
                        binding.OutputDataScope, tool.DescriptorName, arguments, deadline.Token).ConfigureAwait(false);
                    result = MapRegistryResult(turn, callId, tool, invocation);
                    if (result.Status == AgentToolResultStatus.Succeeded &&
                        !await IsReleaseStillAuthorizedAsync(session, turn, tool.DescriptorName, binding, deadline.Token)
                            .ConfigureAwait(false))
                    {
                        // Revoked principal, changed policy or rebound destination: the data is not released. An applied
                        // write stays reported as possibly effective (never as a clean denial), without its output.
                        result = tool.IsWrite
                            ? ToolFailure(turn, callId, AgentToolResultStatus.OutcomeUnknown, AppliedOutputWithheldCode)
                            : ToolFailure(turn, callId, AgentToolResultStatus.Denied, PermissionDeniedCode);
                    }
                }
            }
        }
        catch (OperationCanceledException) when (deadline.IsCancellationRequested)
        {
            // Once dispatched, a cancelled call may still have run: report OutcomeUnknown, never a rollback. A write
            // whose human approval was pending or refused could not have been sent (the registry holds no ticket).
            result = MayHaveBeenSent(started, write, tool.DescriptorName == AgentToolRegistry.CreateWorkspaceFileToolName)
                ? ToolFailure(turn, callId, AgentToolResultStatus.OutcomeUnknown, ToolOutcomeUnknownCode)
                : turn.Token.IsCancellationRequested
                    ? ToolFailure(turn, callId, AgentToolResultStatus.Cancelled, "ToolCancelled")
                    : ToolFailure(turn, callId, AgentToolResultStatus.Failed, "ToolDeadlineExceeded");
        }
        catch (Exception)
        {
            result = MayHaveBeenSent(started, write, tool.DescriptorName == AgentToolRegistry.CreateWorkspaceFileToolName)
                ? ToolFailure(turn, callId, AgentToolResultStatus.OutcomeUnknown, ToolOutcomeUnknownCode)
                : ToolFailure(turn, callId, AgentToolResultStatus.Failed, "ToolDispatchFailed");
        }
        finally
        {
            if (globalSlot)
            {
                globalToolSlots.Release();
            }

            if (sessionSlot)
            {
                session.ToolSlots.Release();
            }

            if (write is not null)
            {
                ExitWrite(session, write);
            }
        }

        if (!PublishToolTerminal(turn, callId, result.Status, result.ErrorCode) || turn.Token.IsCancellationRequested)
        {
            return; // Late result of a finished or cancelled turn: discarded, not delivered.
        }

        try
        {
            await session.ProviderSession.SubmitToolResultAsync(result, turn.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (turn.Token.IsCancellationRequested)
        {
        }
        catch (Exception)
        {
            turn.Fail("ToolResultDeliveryFailed");
        }
    }

    /// <summary>
    /// Conservative: any started call may have reached MongoDB, except a write whose approval this runtime saw pending or
    /// denied (no single-use ticket was issued, so the registry cannot have dispatched it). With the bridge composed, a
    /// write that never reached its approval (<see cref="AgentRuntimeWriteApprovalPhase.None"/>: intent or preflight still running)
    /// has no ticket either, because the coordinator on the same bridge only issues tickets through this runtime's
    /// approval. Workspace file creation uses another confirmation path, so a started call remains conservative.
    /// Without the bridge an unseen approval may have produced a ticket, so it stays uncertain.
    /// </summary>
    private bool MayHaveBeenSent(bool started, AgentRuntimeWriteCallState? write, bool workspaceFileCreation) =>
        started && (workspaceFileCreation || write is null || write.Phase == AgentRuntimeWriteApprovalPhase.Granted ||
                    (write.Phase == AgentRuntimeWriteApprovalPhase.None && !writeApprovalsBridged));

    private static AgentRuntimeWriteCallState? TryEnterWrite(
        AgentRuntimeSessionState session, AgentRuntimeTurnState turn, AgentToolCallId callId, CancellationTokenSource deadline)
    {
        lock (session.Gate)
        {
            if (session.ActiveWrite is not null)
            {
                return null;
            }

            var write = new AgentRuntimeWriteCallState(turn, callId, deadline);
            session.ActiveWrite = write;
            return write;
        }
    }

    private static void ExitWrite(AgentRuntimeSessionState session, AgentRuntimeWriteCallState write)
    {
        write.Release();
        lock (session.Gate)
        {
            if (ReferenceEquals(session.ActiveWrite, write))
            {
                session.ActiveWrite = null;
            }
        }
    }

    private static AgentInvocationContext? CreateInvocationContext(AgentRuntimeSessionState session, AgentRuntimeTurnState turn,
        AgentToolBinding binding, int? resultBudgetBytes = null)
    {
        if (!MatchesSession(session, binding))
        {
            return null;
        }

        try
        {
            return new AgentInvocationContext(session.ProviderId, null,
                Guid.ParseExact(turn.SessionId.Value, "N"), Guid.ParseExact(turn.TurnId.Value, "N"))
            {
                ResultBudgetBytes = resultBudgetBytes,
            };
        }
        catch (Exception)
        {
            return null;
        }
    }

    /// <summary>
    /// The destination comes from the provider declaration: an external provider only ever receives
    /// <c>ProviderExternal(its id)</c>; <c>Local</c> is valid only for a provider declared local. Any divergence denies.
    /// </summary>
    private static bool MatchesSession(AgentRuntimeSessionState session, AgentToolBinding binding) =>
        binding.Principal is not null && binding.Destination is not null &&
        Enum.IsDefined(binding.OutputDataScope) && binding.Destination == session.OutputDestination;

    /// <summary>Revalidation right before publication to the provider (after the registry, which may have blocked).</summary>
    private async Task<bool> IsReleaseStillAuthorizedAsync(
        AgentRuntimeSessionState session, AgentRuntimeTurnState turn, string toolName, AgentToolBinding original, CancellationToken cancellationToken)
    {
        try
        {
            if (!await principalAuthority!.IsCurrentAsync(original.Principal, cancellationToken).ConfigureAwait(false))
            {
                return false;
            }

            var current = await toolBindings!.ResolveAsync(turn.SessionId, turn.TurnId, session.ProviderId, toolName,
                cancellationToken).ConfigureAwait(false);
            return current is not null && MatchesSession(session, current) &&
                current.Principal.Id == original.Principal.Id &&
                current.Principal.PolicyRevision == original.Principal.PolicyRevision &&
                current.OutputDataScope == original.OutputDataScope;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception)
        {
            return false;
        }
    }

    private AgentToolResult MapRegistryResult(
        AgentRuntimeTurnState turn, AgentToolCallId callId, AgentRuntimeToolCallState tool, AgentToolInvocationResult invocation)
    {
        if (invocation.Succeeded)
        {
            if (invocation.StructuredContentJson is { } data && data.Length <= options.MaxToolResultChars)
            {
                return new AgentToolResult(turn.SessionId, turn.TurnId, callId, AgentToolResultStatus.Succeeded, data);
            }

            // An applied write whose confirmation cannot be delivered took effect anyway: never a clean failure.
            return tool.IsWrite
                ? ToolFailure(turn, callId, AgentToolResultStatus.OutcomeUnknown, AppliedOutputWithheldCode)
                : ToolFailure(turn, callId, AgentToolResultStatus.Failed, "ToolResultTooLarge");
        }

        // Failures carry no data. Uncertain or applied-but-withheld writes are OutcomeUnknown: the provider is told the
        // effect may exist, withheld output is never re-sent and the runtime never replays the call.
        var code = SafeCode(invocation.ErrorCode) ?? "ToolFailed";
        return code switch
        {
            PermissionDeniedCode or "ApprovalRejected" or "ApprovalExpired" or "ApprovalUnavailable" or "ApprovalInvalid" or
                "ConfirmationRejected" or "ConfirmationExpired" or "ToolCallLimitExceeded" =>
                ToolFailure(turn, callId, AgentToolResultStatus.Denied, code),
            RegistryOutcomeUnknownCode =>
                ToolFailure(turn, callId, AgentToolResultStatus.OutcomeUnknown, ToolOutcomeUnknownCode),
            AppliedAuditPendingCode or AppliedOutputWithheldCode or "FileCreatedAuditIncomplete" =>
                ToolFailure(turn, callId, AgentToolResultStatus.OutcomeUnknown, code),
            _ => ToolFailure(turn, callId, AgentToolResultStatus.Failed, code),
        };
    }

    private static AgentToolResult ToolFailure(
        AgentRuntimeTurnState turn, AgentToolCallId callId, AgentToolResultStatus status, string code) =>
        new(turn.SessionId, turn.TurnId, callId, status, ErrorCode: code);

    /// <summary>Only short ASCII identifiers leave as codes; anything else could carry untrusted text.</summary>
    internal static string? SafeCode(string? code) =>
        code is { Length: > 0 and <= 64 } && code.All(char.IsAsciiLetterOrDigit) ? code : code is null ? null : "ToolFailed";

    private static bool MarkToolStarted(AgentRuntimeTurnState turn, AgentToolCallId callId)
    {
        lock (turn.Gate)
        {
            if (turn.Finalized || !turn.Tools.TryGetValue(callId, out var tool) || tool.Terminal)
            {
                return false;
            }

            tool.Started = true;
            return turn.Queue.TryEnqueueControl(sequence => turn.Create(sequence, AgentEventKind.ToolStarted,
                toolCallId: callId, toolName: tool.DescriptorName));
        }
    }

    /// <summary>Publishes the single terminal event of a call; false when it already has one or the turn ended.</summary>
    private static bool PublishToolTerminal(AgentRuntimeTurnState turn, AgentToolCallId callId, AgentToolResultStatus status, string? errorCode)
    {
        lock (turn.Gate)
        {
            if (turn.Finalized || !turn.Tools.TryGetValue(callId, out var tool) || tool.Terminal)
            {
                return false;
            }

            tool.Terminal = true;
            turn.ToolOutcomeUnknown |= status == AgentToolResultStatus.OutcomeUnknown;
            var kind = status == AgentToolResultStatus.Succeeded ? AgentEventKind.ToolCompleted : AgentEventKind.ToolFailed;
            return turn.Queue.TryEnqueueControl(sequence => turn.Create(sequence, kind, errorCode: errorCode,
                toolCallId: callId, toolName: tool.DescriptorName, toolStatus: status));
        }
    }
}
