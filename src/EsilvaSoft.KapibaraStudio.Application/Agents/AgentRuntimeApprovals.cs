using System.Diagnostics;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;

/// <summary>Verifica decisões humanas e resolve expiração e cancelamento no turno de origem.</summary>
internal sealed class AgentRuntimeApprovals(
    AgentRuntimeOptions options,
    AgentRuntimeInteractionGuard guard,
    Func<bool> isDisposed)
{
    internal async Task DecideApprovalAsync(AgentApprovalDecision decision, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(decision);
        AgentRuntimeInteractionGuard.ValidateSessionId(decision.SessionId);
        if (!decision.TurnId.IsValid || !decision.ApprovalId.IsValid || !Enum.IsDefined(decision.Outcome))
        {
            throw new AgentRuntimeException("InvalidApprovalDecision", "Approval identity is invalid.");
        }

        var session = guard.FindSession(decision.SessionId);
        var turn = AgentRuntimeInteractionGuard.FindActiveTurn(session, decision.TurnId, "UnknownApproval", "Approval is unavailable or already decided.");
        AgentRuntimeApprovalState approval;
        lock (turn.Gate)
        {
            if (turn.Finalizing || !turn.Approvals.TryGetValue(decision.ApprovalId, out var found) ||
                found.State != AgentRuntimeInteractionState.Pending)
            {
                throw new AgentRuntimeException("UnknownApproval", "Approval is unavailable or already decided.");
            }

            approval = found;
            approval.State = AgentRuntimeInteractionState.Submitting;
        }

        using var linked = CancellationTokenSource.CreateLinkedTokenSource(turn.Token, cancellationToken);
        var consumed = false;
        try
        {
            // The decision must come from the trusted approver; provider or model output can never reach this path.
            if (!await guard.ValidateWithAuthorityAsync(authority => authority.ValidateApprovalDecisionAsync(decision, linked.Token))
                    .ConfigureAwait(false))
            {
                linked.Token.ThrowIfCancellationRequested();
                throw new AgentRuntimeException("UntrustedApprovalDecision", "Approval was not verified by the approver.");
            }

            linked.Token.ThrowIfCancellationRequested();
            consumed = true;
            if (IsExpired(approval))
            {
                var denial = turn.TryStartTracked(() => DenyExpiredApprovalAsync(session, turn, decision.ApprovalId, approval));
                if (denial is not null)
                {
                    await denial.ConfigureAwait(false);
                }

                throw new AgentRuntimeException("ApprovalExpired", "Approval expired.");
            }

            if (approval.RegistryDecision is not null)
            {
                // Registry write approval: the verified human decision answers the approval coordinator (which alone
                // issues the single-use ticket); it is never forwarded to the provider.
                if (!ResolveRegistryApproval(turn, decision.ApprovalId, approval, decision.Outcome, null))
                {
                    throw new AgentRuntimeException("UnknownApproval", "Approval is no longer active.");
                }

                return;
            }

            if (!PublishApprovalTerminal(turn, decision.ApprovalId, decision.Outcome, null))
            {
                throw new AgentRuntimeException("UnknownApproval", "Approval is no longer active.");
            }

            var delivery = turn.TryStartTracked(() => session.ProviderSession.SubmitApprovalAsync(decision, linked.Token))
                ?? throw new AgentRuntimeException("UnknownApproval", "Approval is no longer active.");
            await delivery.ConfigureAwait(false);
        }
        catch (AgentRuntimeException)
        {
            throw;
        }
        catch (OperationCanceledException) when (linked.IsCancellationRequested)
        {
            if (consumed && !turn.Token.IsCancellationRequested)
            {
                turn.Fail("ApprovalDeliveryFailed");
            }

            throw;
        }
        catch (Exception)
        {
            turn.Fail("ApprovalDeliveryFailed");
            throw new AgentRuntimeException("ApprovalDeliveryFailed", "Approval delivery could not be confirmed.");
        }
        finally
        {
            bool expireNow;
            lock (turn.Gate)
            {
                // A rejected or cancelled decision reached nobody: the approval stays answerable by the real approver,
                // unless it expired meanwhile, in which case it is denied now (the timer skipped it while validating).
                // A registry approval already resolved meanwhile (cancellation, coordinator expiry) stays answered.
                var resolved = approval.RegistryDecision?.Task.IsCompleted == true;
                expireNow = !consumed && !resolved && IsExpired(approval) && !turn.Finalizing;
                approval.State = consumed || resolved || expireNow ? AgentRuntimeInteractionState.Answered : AgentRuntimeInteractionState.Pending;
            }

            if (expireNow)
            {
                _ = turn.TryStartTracked(() => DenyExpiredApprovalAsync(session, turn, decision.ApprovalId, approval));
            }
        }
    }

    /// <summary>Monotonic check: wall-clock changes cannot extend or shorten an approval window.</summary>
    private static bool IsExpired(AgentRuntimeApprovalState approval) =>
        Volatile.Read(ref approval.ExpiredFlag) != 0 ||
        Stopwatch.GetElapsedTime(approval.RequestedAtTimestamp) >= approval.Window;

    internal async Task<bool> HandleApprovalRequestAsync(AgentRuntimeSessionState session, AgentRuntimeTurnState turn, AgentProviderEvent item)
    {
        if (item.ApprovalId is not { } approvalId)
        {
            turn.Fail("ProviderProtocolViolation");
            return false;
        }

        bool limitExceeded;
        lock (turn.Gate)
        {
            if (turn.Approvals.ContainsKey(approvalId))
            {
                return true; // Duplicate request: discarded.
            }

            limitExceeded = turn.Approvals.Count >= options.MaxApprovalsPerTurn;
        }

        if (limitExceeded)
        {
            turn.Fail("ApprovalLimitExceeded");
            return false;
        }

        if (!await guard.ValidateWithAuthorityAsync(authority =>
                authority.ValidateApprovalRequestAsync(turn.SessionId, turn.TurnId, approvalId, turn.Token)).ConfigureAwait(false))
        {
            turn.Fail("UntrustedApprovalRequest");
            return false;
        }

        var approval = new AgentRuntimeApprovalState
        {
            State = AgentRuntimeInteractionState.Pending, RequestedAtTimestamp = Stopwatch.GetTimestamp(), Window = options.ApprovalTimeout,
        };
        lock (turn.Gate)
        {
            if (turn.Finalizing)
            {
                return false;
            }

            if (!turn.Approvals.TryAdd(approvalId, approval))
            {
                return true;
            }

            // Same atomic registration as tools; WaitingApproval holds no runtime lock, connection or tool slot.
            turn.Queue.TryEnqueueControl(sequence =>
            {
                var created = turn.Create(sequence, AgentEventKind.ApprovalRequested, approvalId: approvalId);
                // Display deadline from the runtime's own timeout, anchored on the monotonic start so it never shows
                // more time than enforcement allows; enforcement stays on the monotonic timestamp.
                return created with
                {
                    ApprovalExpiresAtUtc = created.TimestampUtc -
                        Stopwatch.GetElapsedTime(approval.RequestedAtTimestamp) + options.ApprovalTimeout,
                };
            });
        }

        _ = turn.TryStartTracked(() => ExpireApprovalAsync(session, turn, approvalId, approval));
        return true;
    }

    private static async Task ExpireApprovalAsync(AgentRuntimeSessionState session, AgentRuntimeTurnState turn, AgentApprovalId approvalId, AgentRuntimeApprovalState approval)
    {
        try
        {
            await Task.Delay(approval.Window + approval.TimerGrace, turn.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            return;
        }

        lock (turn.Gate)
        {
            Volatile.Write(ref approval.ExpiredFlag, 1);
            if (turn.Finalizing || approval.State != AgentRuntimeInteractionState.Pending)
            {
                return; // A decision under validation re-checks expiry when it is rejected.
            }

            approval.State = AgentRuntimeInteractionState.Answered;
        }

        await DenyExpiredApprovalAsync(session, turn, approvalId, approval).ConfigureAwait(false);
    }

    /// <summary>Expiry fails closed: a provider approval is denied to the provider, a registry one to the coordinator.</summary>
    private static Task DenyExpiredApprovalAsync(
        AgentRuntimeSessionState session, AgentRuntimeTurnState turn, AgentApprovalId approvalId, AgentRuntimeApprovalState approval)
    {
        if (approval.RegistryDecision is null)
        {
            return CompleteApprovalAsync(session, turn, approvalId, AgentApprovalOutcome.Denied, "ApprovalExpired",
                deliver: true);
        }

        ResolveRegistryApproval(turn, approvalId, approval, AgentApprovalOutcome.Denied, "ApprovalExpired");
        return Task.CompletedTask;
    }

    internal async Task<AgentApprovalOutcome?> RequestRegistryWriteApprovalAsync(
        AgentWriteApprovalPrompt prompt, CancellationToken cancellationToken)
    {
        if (isDisposed() || !prompt.SessionId.IsValid || !prompt.TurnId.IsValid ||
            !prompt.ApprovalId.IsValid || prompt.Details is null || guard.TryFindSession(prompt.SessionId) is not { } session)
        {
            return null;
        }

        AgentRuntimeWriteCallState write;
        lock (session.Gate)
        {
            if (session.Closed || session.ActiveWrite is not { } active || active.Turn.TurnId != prompt.TurnId ||
                !ReferenceEquals(session.ActiveTurn, active.Turn))
            {
                return null;
            }

            write = active;
        }

        var turn = write.Turn;
        var approvalId = prompt.ApprovalId;
        // The coordinator may expire sooner than the runtime: enforce and display the earlier deadline.
        var coordinatorRemaining = prompt.Details.ExpiresAtUtc - DateTimeOffset.UtcNow;
        var coordinatorBinds = coordinatorRemaining <= options.ApprovalTimeout;
        var window = coordinatorBinds ? coordinatorRemaining : options.ApprovalTimeout;
        if (window <= TimeSpan.Zero)
        {
            return null;
        }

        var approval = new AgentRuntimeApprovalState
        {
            State = AgentRuntimeInteractionState.Pending,
            RequestedAtTimestamp = Stopwatch.GetTimestamp(),
            Window = window,
            TimerGrace = coordinatorBinds ? options.StopTimeout : TimeSpan.Zero,
            RegistryDecision = new TaskCompletionSource<AgentApprovalOutcome>(TaskCreationOptions.RunContinuationsAsynchronously),
            Write = write,
        };
        lock (turn.Gate)
        {
            if (turn.Finalizing || turn.Token.IsCancellationRequested || cancellationToken.IsCancellationRequested ||
                turn.Approvals.Count >= options.MaxApprovalsPerTurn || turn.Approvals.ContainsKey(approvalId) ||
                !write.TryBeginApproval(window + options.StopTimeout + options.StopTimeout))
            {
                return null;
            }

            turn.Approvals.Add(approvalId, approval);
            // Control publication (bounded by MaxApprovalsPerTurn): an approval is never dropped by back-pressure.
            turn.Queue.TryEnqueueControl(sequence =>
            {
                var created = turn.Create(sequence, AgentEventKind.ApprovalRequested, approvalId: approvalId);
                return created with
                {
                    ApprovalExpiresAtUtc = created.TimestampUtc -
                        Stopwatch.GetElapsedTime(approval.RequestedAtTimestamp) + window,
                };
            });
        }

        var outcome = AgentApprovalOutcome.Denied;
        try
        {
            // Cancelling the turn (or the call deadline, which it drives) cancels the coordinator token: deny now.
            using var registration = cancellationToken.Register(() => ResolveRegistryApproval(turn, approvalId, approval,
                AgentApprovalOutcome.Denied, turn.Token.IsCancellationRequested ? "ApprovalCancelled" : "ApprovalExpired"));
            if (turn.TryStartTracked(() => ExpireApprovalAsync(session, turn, approvalId, approval)) is null)
            {
                ResolveRegistryApproval(turn, approvalId, approval, AgentApprovalOutcome.Denied, "ApprovalCancelled");
            }

            try
            {
                outcome = await approval.RegistryDecision.Task
                    .WaitAsync(window + options.StopTimeout + options.StopTimeout, CancellationToken.None)
                    .ConfigureAwait(false);
            }
            catch (TimeoutException)
            {
                ResolveRegistryApproval(turn, approvalId, approval, AgentApprovalOutcome.Denied, "ApprovalExpired");
                outcome = await approval.RegistryDecision.Task.ConfigureAwait(false);
            }

            return outcome;
        }
        finally
        {
            write.EndApproval(outcome == AgentApprovalOutcome.Granted, options.ToolTimeout);
        }
    }

    /// <summary>
    /// Single terminal of a registry approval: publishes Granted/Denied and answers the coordinator atomically, so the
    /// event shown to the user and the verdict that may produce a ticket can never disagree. False if already resolved.
    /// </summary>
    private static bool ResolveRegistryApproval(
        AgentRuntimeTurnState turn, AgentApprovalId approvalId, AgentRuntimeApprovalState approval, AgentApprovalOutcome outcome, string? errorCode)
    {
        lock (turn.Gate)
        {
            if (approval.RegistryDecision is not { } decision || decision.Task.IsCompleted)
            {
                return false;
            }

            approval.State = AgentRuntimeInteractionState.Answered;
            // No event after the turn terminal (it already published ApprovalDenied); the verdict is still denied.
            var effective = turn.Finalized ? AgentApprovalOutcome.Denied : outcome;
            _ = PublishApprovalTerminal(turn, approvalId, effective, errorCode);
            decision.TrySetResult(effective);
            return !turn.Finalized;
        }
    }

    /// <summary>Denial generated by the runtime (expiry). It fails closed and needs no approver.</summary>
    private static async Task CompleteApprovalAsync(
        AgentRuntimeSessionState session, AgentRuntimeTurnState turn, AgentApprovalId approvalId, AgentApprovalOutcome outcome, string? errorCode,
        bool deliver)
    {
        if (!PublishApprovalTerminal(turn, approvalId, outcome, errorCode) || !deliver || turn.Token.IsCancellationRequested)
        {
            return;
        }

        try
        {
            await session.ProviderSession.SubmitApprovalAsync(
                new AgentApprovalDecision(turn.SessionId, turn.TurnId, approvalId, outcome), turn.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (turn.Token.IsCancellationRequested)
        {
        }
        catch (Exception)
        {
            turn.Fail("ApprovalDeliveryFailed");
        }
    }

    private static bool PublishApprovalTerminal(
        AgentRuntimeTurnState turn, AgentApprovalId approvalId, AgentApprovalOutcome outcome, string? errorCode)
    {
        lock (turn.Gate)
        {
            if (turn.Finalized || !turn.Approvals.TryGetValue(approvalId, out var approval) || approval.Terminal)
            {
                return false;
            }

            approval.Terminal = true;
            var kind = outcome == AgentApprovalOutcome.Granted ? AgentEventKind.ApprovalGranted : AgentEventKind.ApprovalDenied;
            return turn.Queue.TryEnqueueControl(sequence => turn.Create(sequence, kind, errorCode: errorCode,
                approvalId: approvalId));
        }
    }
}
