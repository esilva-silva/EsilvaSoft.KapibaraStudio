using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;

/// <summary>Coordena o fluxo do provedor, a drenagem do enumerador e o encerramento de cada turno.</summary>
internal sealed class AgentRuntimeTurnPump(
    AgentRuntimeOptions options,
    IAgentNativeChatTurnScopes? nativeChatTurnScopes,
    AgentRuntimeProviderEvents providerEvents,
    Func<AgentRuntimeSessionState, AgentTurnId, Task<bool>> interruptProviderAsync,
    Func<AgentSessionId, AgentRuntimeSessionState, Task<bool>> beginCloseSession)
{
    internal async Task RunTurnTimerAsync(AgentRuntimeTurnState turn)
    {
        try
        {
            await Task.Delay(options.TurnTimeout, turn.Token).ConfigureAwait(false);
            turn.RequestCancel(AgentRuntimeTurnCancelReason.TimedOut);
        }
        catch (OperationCanceledException)
        {
            // The turn ended first.
        }
    }

    internal async Task RunPumpAsync(AgentRuntimeSessionState session, AgentRuntimeTurnState turn)
    {
        IAsyncEnumerator<AgentProviderEvent>? enumerator = null;
        Task<bool>? moveTask = null;
        var naturalEnd = false;
        try
        {
            try
            {
                enumerator = session.ProviderSession.RunTurnAsync(turn.Request, turn.Token).GetAsyncEnumerator(turn.Token);
            }
            catch (OperationCanceledException) when (turn.Token.IsCancellationRequested)
            {
            }
            catch (Exception)
            {
                turn.SetFailure("ProviderFailure");
            }

            while (enumerator is not null && !turn.Token.IsCancellationRequested)
            {
                bool hasNext;
                AgentProviderEvent? item;
                try
                {
                    moveTask = enumerator.MoveNextAsync().AsTask();
                    // A provider that ignores its token cannot hold the turn: waiting is bounded by the turn token.
                    hasNext = await moveTask.WaitAsync(turn.Token).ConfigureAwait(false);
                    moveTask = null;
                    item = hasNext ? enumerator.Current : null;
                }
                catch (OperationCanceledException) when (turn.Token.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception)
                {
                    turn.SetFailure("ProviderFailure");
                    break;
                }

                if (!hasNext)
                {
                    naturalEnd = true;
                    break;
                }

                if (turn.Token.IsCancellationRequested)
                {
                    break;
                }

                if (item is not null && !await providerEvents.HandleProviderEventAsync(session, turn, item).ConfigureAwait(false))
                {
                    break;
                }
            }
        }
        catch (Exception)
        {
            turn.SetFailure("RuntimeFailure");
        }
        finally
        {
            await FinishTurnAsync(session, turn, enumerator, moveTask, naturalEnd).ConfigureAwait(false);
        }
    }

    private async Task FinishTurnAsync(
        AgentRuntimeSessionState session, AgentRuntimeTurnState turn, IAsyncEnumerator<AgentProviderEvent>? enumerator, Task<bool>? moveTask,
        bool naturalEnd)
    {
        var drained = false;
        try
        {
            var interrupted = !naturalEnd && turn.Token.IsCancellationRequested;
            var interruptTask = interrupted ? interruptProviderAsync(session, turn.TurnId) : Task.FromResult(true);
            var drainTask = Task.Run(() => DrainEnumeratorAsync(enumerator, moveTask));

            // Stop timers and dispatches; the first recorded reason is kept.
            turn.RequestCancel(AgentRuntimeTurnCancelReason.Finished);
            Task[] background;
            lock (turn.Gate)
            {
                turn.Finalizing = true;
                background = [.. turn.Background];
            }

            var backgroundTask = Task.WhenAll(background);
            _ = Task.WhenAll(drainTask, backgroundTask).ContinueWith(
                static (_, state) => ((AgentRuntimeTurnState)state!).Drained.TrySetResult(), turn, CancellationToken.None,
                TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);

            try
            {
                var results = await Task.WhenAll(drainTask, interruptTask)
                    .WaitAsync(options.StopTimeout, CancellationToken.None).ConfigureAwait(false);
                drained = results.All(static value => value);
            }
            catch (Exception)
            {
                drained = false;
            }

            try
            {
                await backgroundTask.WaitAsync(options.StopTimeout, CancellationToken.None).ConfigureAwait(false);
            }
            catch (Exception)
            {
                // Unfinished dispatches are published below as OutcomeUnknown; their late results are discarded.
            }

            if (drained && !naturalEnd)
            {
                // Only after the adapter confirmed it stopped (stream disposed): its report is final and cannot race.
                turn.CancellationReport = QueryCancellationReport(session, turn.TurnId);
            }
        }
        catch (Exception)
        {
            drained = false;
            turn.Drained.TrySetResult();
        }
        finally
        {
            PublishTerminal(session, turn, drained, naturalEnd);
            if (nativeChatTurnScopes is not null &&
                Guid.TryParseExact(turn.SessionId.Value, "N", out var scopeSession) &&
                Guid.TryParseExact(turn.TurnId.Value, "N", out var scopeTurn))
                nativeChatTurnScopes.Remove(scopeSession, scopeTurn);
            turn.DetachCancellation();
        }
    }

    private void PublishTerminal(AgentRuntimeSessionState session, AgentRuntimeTurnState turn, bool drained, bool naturalEnd)
    {
        lock (session.Gate)
        {
            if (!drained)
            {
                // An adapter that did not confirm it stopped is not reused.
                _ = beginCloseSession(turn.SessionId, session);
            }

            lock (turn.Gate)
            {
                turn.Finalizing = true;
                turn.Finalized = true;
                var terminals = new List<Func<long, AgentEvent>>();
                if (turn.ReasoningOpen)
                {
                    turn.ReasoningOpen = false;
                    var reasoningOutcome = naturalEnd || turn.FailureCode is not null
                        ? AgentTurnOutcome.Failed
                        : turn.Reason == AgentRuntimeTurnCancelReason.TimedOut ? AgentTurnOutcome.TimedOut : AgentTurnOutcome.Cancelled;
                    terminals.Add(sequence => turn.Create(sequence, AgentEventKind.ReasoningCompleted, outcome: reasoningOutcome));
                }
                foreach (var message in turn.Messages.Values.Where(static item => item.Open))
                {
                    message.Open = false;
                    var messageId = message.Id;
                    terminals.Add(sequence => turn.Create(sequence, AgentEventKind.MessageCompleted, messageId: messageId));
                }

                foreach (var (callId, tool) in turn.Tools.Where(static item => !item.Value.Terminal))
                {
                    tool.Terminal = true;
                    var status = tool.Started ? AgentToolResultStatus.OutcomeUnknown : AgentToolResultStatus.Cancelled;
                    turn.ToolOutcomeUnknown |= status == AgentToolResultStatus.OutcomeUnknown;
                    var name = tool.DescriptorName;
                    terminals.Add(sequence => turn.Create(sequence, AgentEventKind.ToolFailed,
                        errorCode: status == AgentToolResultStatus.OutcomeUnknown ? "ToolOutcomeUnknown" : "ToolCancelled",
                        toolCallId: callId, toolName: name, toolStatus: status));
                }

                foreach (var observed in turn.ObservedTools.Values.Where(static item => !item.Terminal))
                {
                    // A native tool seen starting may have run (and its data reached the provider); display only, so the
                    // turn outcome is not affected.
                    observed.Terminal = true;
                    var publishedId = observed.PublishedId;
                    var observedName = observed.Name;
                    terminals.Add(sequence => turn.Create(sequence, AgentEventKind.ToolFailed, errorCode: "ObservedToolUnconfirmed",
                        toolCallId: publishedId, toolName: observedName, toolStatus: AgentToolResultStatus.OutcomeUnknown,
                        observed: true));
                }

                foreach (var (approvalId, approval) in turn.Approvals.Where(static item => !item.Value.Terminal))
                {
                    approval.Terminal = true;
                    // A registry write approval still waiting answers the coordinator denied: no ticket, no write.
                    approval.RegistryDecision?.TrySetResult(AgentApprovalOutcome.Denied);
                    terminals.Add(sequence => turn.Create(sequence, AgentEventKind.ApprovalDenied,
                        errorCode: "ApprovalCancelled", approvalId: approvalId));
                }

                var (outcome, errorCode) = ResolveOutcome(turn, drained, naturalEnd);
                if (errorCode is not null)
                {
                    terminals.Add(sequence => turn.Create(sequence, AgentEventKind.AgentError, errorCode: errorCode) with
                    {
                        ToolCallRejection = errorCode == "InvalidToolCallFormat" ? turn.ToolCallRejection : null,
                    });
                }

                terminals.Add(sequence => turn.Create(sequence, AgentEventKind.TaskCompleted, outcome: outcome));
                turn.Queue.Complete(terminals);
            }

            if (ReferenceEquals(session.ActiveTurn, turn))
            {
                session.ActiveTurn = null;
            }
        }
    }

    private static (AgentTurnOutcome Outcome, string? ErrorCode) ResolveOutcome(AgentRuntimeTurnState turn, bool drained, bool naturalEnd)
    {
        if (!drained)
        {
            return (AgentTurnOutcome.OutcomeUnknown, "InterruptionUnconfirmed");
        }

        // A tool whose effect is uncertain (sent write, applied-but-withheld output) makes the whole turn uncertain,
        // however it ended: a natural end, a failure or a cancellation never reads as a clean outcome.
        if (turn.ToolOutcomeUnknown)
        {
            return (AgentTurnOutcome.OutcomeUnknown, turn.FailureCode ?? "ToolOutcomeUnknown");
        }

        if (turn.FailureCode is { } failure)
        {
            return (AgentTurnOutcome.Failed, failure);
        }

        if (naturalEnd)
        {
            return (AgentTurnOutcome.Completed, null);
        }

        var (outcome, errorCode) = turn.Reason switch
        {
            AgentRuntimeTurnCancelReason.None or AgentRuntimeTurnCancelReason.Finished => (AgentTurnOutcome.Completed, (string?)null),
            AgentRuntimeTurnCancelReason.TimedOut => (AgentTurnOutcome.TimedOut, "TurnTimedOut"),
            AgentRuntimeTurnCancelReason.ConsumerUnavailable => (AgentTurnOutcome.Cancelled, "ConsumerUnavailable"),
            _ => (AgentTurnOutcome.Cancelled, null),
        };

        // Precedence: unconfirmed interruption, uncertain tool, failure, natural end and timeout are decided above. The
        // adapter report can only turn a cancellation into OutcomeUnknown (the request already reached the provider);
        // it never makes an outcome cleaner and never implies rollback.
        return outcome == AgentTurnOutcome.Cancelled &&
            turn.CancellationReport == AgentTurnCancellationReport.MayHaveTakenEffect
                ? (AgentTurnOutcome.OutcomeUnknown, errorCode ?? "CancelledAfterSend")
                : (outcome, errorCode);
    }

    /// <summary>A throwing or undefined report is treated conservatively as possibly effective.</summary>
    private static AgentTurnCancellationReport QueryCancellationReport(AgentRuntimeSessionState session, AgentTurnId turnId)
    {
        try
        {
            var report = session.ProviderSession.GetCancellationReport(turnId);
            return Enum.IsDefined(report) ? report : AgentTurnCancellationReport.MayHaveTakenEffect;
        }
        catch (Exception)
        {
            return AgentTurnCancellationReport.MayHaveTakenEffect;
        }
    }

    private static async Task<bool> DrainEnumeratorAsync(IAsyncEnumerator<AgentProviderEvent>? enumerator, Task<bool>? moveTask)
    {
        try
        {
            if (moveTask is not null)
            {
                try
                {
                    await moveTask.ConfigureAwait(false);
                }
                catch (Exception)
                {
                    // The adapter already ended the pending MoveNext call.
                }
            }

            if (enumerator is not null)
            {
                await enumerator.DisposeAsync().ConfigureAwait(false);
            }

            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }
}
