using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Desktop.Agents;

namespace EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

internal sealed class AgentChatTurnPump(
    AgentChatServices services,
    AgentChatTurnSessions sessions,
    AgentChatTurnEvents events,
    Func<string?, string> safeCode,
    Action<AgentChatConversation> refreshActiveState)
{
    internal async Task RunTurnAsync(AgentChatTurnRun run, string providerId, string? modelId, string? workingDirectory,
        AgentTurnRequest request, bool newCopilotReservation)
    {
        var runtime = services.Runtime!;
        var terminalEventReceived = false;
        try
        {
            var sessionId = await sessions.EnsureSessionAsync(runtime, run.Conversation, providerId, modelId, run.LocalPackage, workingDirectory,
                run.PersistProviderSession, newCopilotReservation, run.Cancellation.Token);
            run.SessionId = sessionId;
            run.Conversation.SessionId = sessionId;
            if (!ReferenceEquals(run.Conversation.Turn, run))
            {
                return;
            }

            events.RefreshRunningState(run);
            await foreach (var item in runtime.RunTurnAsync(sessionId, request, run.Cancellation.Token))
            {
                // Events of another session/turn, or arriving after this turn stopped being current, are discarded.
                if (!ReferenceEquals(run.Conversation.Turn, run) || item.SessionId != sessionId || item.TurnId != run.TurnId)
                {
                    continue;
                }

                events.Apply(run, item);
                terminalEventReceived |= item.Kind == AgentEventKind.TaskCompleted;
            }
        }
        catch (OperationCanceledException) when (run.Cancellation.IsCancellationRequested)
        {
            if (ReferenceEquals(run.Conversation.Turn, run) && run.Conversation.IsBusy)
            {
                events.Finish(run, AgentTurnOutcome.Cancelled);
            }
        }
        catch (AgentRuntimeException exception)
        {
            if (exception.Code == "SessionBusy" || exception.Code == "UnknownSession")
            {
                sessions.ForgetSession(run.Conversation);
            }

            run.ErrorCode = safeCode(exception.Code);
            if (ReferenceEquals(run.Conversation.Turn, run))
            {
                events.Finish(run, AgentTurnOutcome.Failed);
            }
        }
        catch (Exception)
        {
            run.ErrorCode = "RuntimeFailure";
            if (ReferenceEquals(run.Conversation.Turn, run))
            {
                events.Finish(run, AgentTurnOutcome.Failed);
            }
        }
        finally
        {
            if (ReferenceEquals(run.Conversation.Turn, run))
            {
                if (run.Conversation.IsBusy && !terminalEventReceived)
                {
                    // The stream ended without a terminal event: never report success.
                    events.Finish(run, AgentTurnOutcome.OutcomeUnknown);
                }

                run.Conversation.Turn = null;
            }

            run.DisposeCancellation();
            refreshActiveState(run.Conversation);
        }
    }
}
